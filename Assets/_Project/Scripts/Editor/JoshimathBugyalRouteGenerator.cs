#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using HillDrive.CameraSystem;
using HillDrive.Environment;
using HillDrive.Gameplay;
using HillDrive.Gameplay.Traffic;
using HillDrive.InputSystem;
using HillDrive.UI;
using HillDrive.Vehicle;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Splines;

namespace HillDrive.Editor
{
    /// <summary>
    /// Builds the grand 6-zone Himalayan Expedition map (JoshimathBugyalRoute.unity) modeled directly
    /// after all reference images in D:\Unity\Assets\Images Routes:
    ///   Zone 1 (0-14%):   Forest Checkpost (stone hut, boom barrier, cones) & dense Deodar Pine Valley
    ///   Zone 2 (14-28%):  Kausani Tea Gardens (stepped emerald terraces, Chai stall) & Pahadi Village
    ///   Zone 3 (28-44%):  BRO 180-deg Hairpin Bend (convex mirror) & Landslide / Sinking Road Zone
    ///   Zone 4 (44-58%):  Glacial River Bed Ford (WaterWadingVolume, boulders, stone cairns, prayer flags)
    ///   Zone 5 (58-78%):  High-Altitude Snowy Cliff Gorge ("Narrow Gap" + BRO parapets + traffic)
    ///   Zone 6 (78-100%): Alpine Bugyal Meadow (prayer flag gateway, cairns, grazing livestock, snow peaks)
    /// </summary>
    public static class JoshimathBugyalRouteGenerator
    {
        public const string ScenePath = "Assets/_Project/Scenes/JoshimathBugyalRoute.unity";
        private const string AssetDir = "Assets/_Project/Terrain/JoshimathBugyal";
        private const string TerrainDataPath = AssetDir + "/JoshimathBugyalTerrainData.asset";
        private const string RoadMeshPath = AssetDir + "/JoshimathBugyalRoadMesh.asset";
        private const string ShoulderMeshPath = AssetDir + "/JoshimathBugyalShoulderMesh.asset";

        private struct RoadSample
        {
            public Vector3 Position;
            public Vector3 Forward;
            public Vector3 Right;
            public float HalfWidth;
            public float T;
        }

        [MenuItem("HillDrive/Environment/Build Joshimath-Bugyal Grand Route")]
        public static void BuildJoshimathBugyalMap()
        {
            if (!AssetDatabase.IsValidFolder(AssetDir))
                AssetDatabase.CreateFolder("Assets/_Project/Terrain", "JoshimathBugyal");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);

            // 1. Build 3.6 km scenic 6-zone Himalayan route spline
            var roadRoot = new GameObject("MountainRoadRoot");
            var splineGo = new GameObject("RoadSpline");
            splineGo.transform.SetParent(roadRoot.transform, false);
            var splineContainer = splineGo.AddComponent<SplineContainer>();
            Spline spline = splineContainer.Spline;
            spline.Closed = false;

            List<Vector3> waypoints = BuildRouteWaypoints();
            foreach (var wp in waypoints)
                spline.Add(new BezierKnot((float3)wp), TangentMode.AutoSmooth);

            float totalLength = spline.GetLength();
            int sampleCount = Mathf.Max(700, Mathf.CeilToInt(totalLength / 2.5f));
            List<RoadSample> samples = SampleSpline(spline, sampleCount);

            // 2. Sculpt 6-zone Himalayan valley + Bugyal alpine meadow terrain with Triplanar material
            Terrain terrain = CreateSixZoneTerrain(samples, spline);

            // 3. Build BRO asphalt road + gravel shoulder meshes
            BuildRoadAndShoulder(roadRoot.transform, samples);

            // 4. Build turquoise glacial valley river + shallow river ford wading zone (Zone 4)
            BuildGlacialRiverAndFord(roadRoot.transform, samples);

            // 5. Place all 6 reference-image signature landmarks & structures
            PlaceSixZoneLandmarks(roadRoot.transform, terrain, samples);

            // 6. Populate GPU-instanced 3D Deodar pines, Buransh trees, cliff plants, and triplanar outcrops
            PopulateValleyFoliage(terrain, samples);
            UttarakhandVisualEnhancer.PlaceBroSignBoards(splineContainer);

            // 7. Spawn Car, Modern HillDriveCanvas.prefab, Camera, Traffic (RoadData + EncounterDirector), Fuel & Atmosphere
            SetupGameplaySystems(roadRoot.transform, terrain, splineContainer, waypoints, samples);
            ConfigureGraphicsAndAtmosphere();

            LayerSetupUtility.SetupLayersAndMatrix();
            EnsureSceneInBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[HD/Bugyal] Built JoshimathBugyalRoute.unity! Length={totalLength:F0}m, Trees={terrain.terrainData.treeInstanceCount}");
        }

        private static List<Vector3> BuildRouteWaypoints()
        {
            // Terrain spans [0..2000] in X and [0..2000] in Z; elevation climbs from 135m to 315m
            return new List<Vector3>
            {
                // Zone 1: Forest Checkpost & Pine Valley (0-14%)
                new Vector3(260f, 138f, 180f),
                new Vector3(310f, 144f, 320f),
                new Vector3(385f, 152f, 460f),
                new Vector3(470f, 160f, 590f),

                // Zone 2: Kausani Tea Gardens & Pahadi Village Terraces (14-28%)
                new Vector3(560f, 170f, 720f),
                new Vector3(645f, 180f, 860f),
                new Vector3(710f, 190f, 1000f),
                new Vector3(755f, 200f, 1130f),

                // Zone 3: BRO Hairpin Switchback & Landslide Zone (28-44%)
                new Vector3(840f, 210f, 1245f),
                new Vector3(950f, 222f, 1290f), // Hairpin apex 1
                new Vector3(925f, 234f, 1175f), // Switchback return
                new Vector3(815f, 242f, 1100f),
                new Vector3(755f, 246f, 1210f), // Hairpin apex 2 -> Landslide stretch
                new Vector3(825f, 240f, 1365f),

                // Zone 4: Glacial River Bed Crossing - dips into river valley (44-58%)
                new Vector3(920f, 222f, 1475f),
                new Vector3(1045f, 212f, 1520f), // Shallow river ford (wading!)
                new Vector3(1170f, 218f, 1510f),
                new Vector3(1285f, 232f, 1465f),

                // Zone 5: High-Altitude Snowy Cliff Gorge "Narrow Gap" (58-78%)
                new Vector3(1395f, 250f, 1385f),
                new Vector3(1490f, 268f, 1275f),
                new Vector3(1560f, 284f, 1140f),
                new Vector3(1615f, 296f, 995f),

                // Zone 6: Open Alpine Bugyal Meadow & Snow-Peak Summit (78-100%)
                new Vector3(1635f, 304f, 845f),
                new Vector3(1615f, 309f, 690f),
                new Vector3(1575f, 313f, 535f),
                new Vector3(1535f, 316f, 390f)
            };
        }

        private static List<RoadSample> SampleSpline(Spline spline, int count)
        {
            var list = new List<RoadSample>(count + 1);
            for (int i = 0; i <= count; i++)
            {
                float t = (float)i / count;
                Vector3 pos = (Vector3)spline.EvaluatePosition(t);
                Vector3 tan = ((Vector3)spline.EvaluateTangent(t)).normalized;
                if (tan.sqrMagnitude < 0.001f) tan = Vector3.forward;
                Vector3 flatFwd = new Vector3(tan.x, 0f, tan.z).normalized;
                if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
                Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;

                // Narrower in cliff gorge (Zone 5), wider in river ford (Zone 4) & Bugyal meadow (Zone 6)
                float hw = 3.55f;
                if (t > 0.45f && t < 0.56f) hw = 4.6f;      // wide rocky river crossing
                else if (t > 0.60f && t < 0.77f) hw = 3.05f; // narrow cliff gap
                else if (t > 0.80f) hw = 4.0f;               // alpine bugyal trail

                list.Add(new RoadSample
                {
                    Position = pos,
                    Forward = tan,
                    Right = right,
                    HalfWidth = hw,
                    T = t
                });
            }
            return list;
        }

        private static Terrain CreateSixZoneTerrain(List<RoadSample> samples, Spline spline)
        {
            const int res = 513;
            const float worldSize = 2000f;
            const float maxHeight = 520f;

            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
            if (td != null) AssetDatabase.DeleteAsset(TerrainDataPath);
            td = new TerrainData
            {
                heightmapResolution = res,
                size = new Vector3(worldSize, maxHeight, worldSize)
            };

            float[,] heights = new float[res, res];

            // Pre-compute fast coarse road lookup
            for (int z = 0; z < res; z++)
            {
                float wz = ((float)z / (res - 1)) * worldSize;
                for (int x = 0; x < res; x++)
                {
                    float wx = ((float)x / (res - 1)) * worldSize;

                    // Find closest road sample
                    float minDistSq = float.MaxValue;
                    int bestIdx = 0;
                    for (int i = 0; i < samples.Count; i += 2)
                    {
                        float dx = wx - samples[i].Position.x;
                        float dz = wz - samples[i].Position.z;
                        float d2 = dx * dx + dz * dz;
                        if (d2 < minDistSq) { minDistSq = d2; bestIdx = i; }
                    }
                    // Refine +/- 2
                    for (int i = Mathf.Max(0, bestIdx - 2); i <= Mathf.Min(samples.Count - 1, bestIdx + 2); i++)
                    {
                        float dx = wx - samples[i].Position.x;
                        float dz = wz - samples[i].Position.z;
                        float d2 = dx * dx + dz * dz;
                        if (d2 < minDistSq) { minDistSq = d2; bestIdx = i; }
                    }

                    var rs = samples[bestIdx];
                    float dist = Mathf.Sqrt(minDistSq);
                    Vector3 toPt = new Vector3(wx - rs.Position.x, 0f, wz - rs.Position.z);
                    float signedRight = Vector3.Dot(toPt, rs.Right);

                    float n1 = Mathf.PerlinNoise(wx * 0.0035f + 11.3f, wz * 0.0035f + 7.1f);
                    float n2 = Mathf.PerlinNoise(wx * 0.014f + 43.2f, wz * 0.014f + 19.8f);
                    float ridgeNoise = (n1 * 0.72f + n2 * 0.28f);

                    float targetY = rs.Position.y;
                    float roadEdge = rs.HalfWidth + 1.6f;

                    if (dist <= roadEdge)
                    {
                        // Smooth road bed slightly under road mesh
                        targetY = rs.Position.y - 0.12f;
                    }
                    else
                    {
                        float away = dist - roadEdge;
                        float blend = Mathf.Clamp01(away / 10f);

                        if (rs.T >= 0.78f)
                        {
                            // Zone 6: Rolling Open Alpine Bugyal Meadow + distant towering peaks
                            float gentleHills = Mathf.Sin(wx * 0.012f) * 6f + (ridgeNoise - 0.45f) * 28f * Mathf.Clamp01(away / 45f);
                            float farPeakBoost = Mathf.Pow(Mathf.Clamp01((away - 95f) / 260f), 1.6f) * (155f + 90f * n1);
                            targetY = rs.Position.y - 0.15f + gentleHills * blend + farPeakBoost;
                        }
                        else if (rs.T >= 0.44f && rs.T <= 0.58f)
                        {
                            // Zone 4: Wide Glacial River Valley & gentle boulder banks
                            float bankRise = Mathf.Pow(Mathf.Clamp01(away / 75f), 1.45f) * (72f + 45f * ridgeNoise);
                            float bedDip = (away < 32f) ? -1.4f * Mathf.Clamp01(away / 14f) : 0f;
                            targetY = rs.Position.y - 0.12f + bedDip + bankRise * blend;
                        }
                        else
                        {
                            // Zones 1, 2, 3, 5: Classic Himalayan mountain cut on Left, deep river valley on Right
                            if (signedRight < 0f)
                            {
                                // Uphill mountain cliff / terraced hillside on Left
                                float slopeRate = (rs.T >= 0.58f) ? 1.05f : (rs.T >= 0.14f && rs.T <= 0.28f ? 0.42f : 0.68f);
                                float climb = Mathf.Min(195f, away * slopeRate) + (ridgeNoise - 0.4f) * 24f * blend;
                                // Stepped terrace shelves in Zone 2 (Kausani Tea Gardens / Village)
                                if (rs.T >= 0.14f && rs.T <= 0.28f && away > 4f && away < 65f)
                                {
                                    climb = Mathf.Floor(climb / 4.2f) * 4.2f + (climb % 4.2f) * 0.28f;
                                }
                                targetY = rs.Position.y + climb * blend;
                            }
                            else
                            {
                                // Valley drop on Right down to glacial river + far mountain rising across river
                                if (away < 82f)
                                {
                                    float drop = Mathf.Min(68f, away * 0.85f);
                                    targetY = rs.Position.y - drop * blend;
                                }
                                else
                                {
                                    float farClimb = (away - 82f) * 0.78f + ridgeNoise * 55f;
                                    targetY = rs.Position.y - 68f + Mathf.Min(230f, farClimb);
                                }
                            }
                        }
                    }

                    heights[z, x] = Mathf.Clamp01(targetY / maxHeight);
                }
            }

            td.SetHeights(0, 0, heights);
            AssetDatabase.CreateAsset(td, TerrainDataPath);

            var terrainGo = Terrain.CreateTerrainGameObject(td);
            terrainGo.name = "JoshimathBugyalTerrain";
            terrainGo.layer = LayerMask.NameToLayer("Terrain") >= 0 ? LayerMask.NameToLayer("Terrain") : 0;

            var terrain = terrainGo.GetComponent<Terrain>();
            var triMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_HimalayanTriplanarTerrain.mat");
            if (triMat != null) terrain.materialTemplate = triMat;
            terrain.drawInstanced = false;
            terrain.treeBillboardDistance = 1200f;
            terrain.treeDistance = 450f;
            terrain.heightmapPixelError = 5f;
            terrain.shadowCastingMode = ShadowCastingMode.On;
            return terrain;
        }

        private static void BuildRoadAndShoulder(Transform parent, List<RoadSample> samples)
        {
            Mesh roadMesh = BuildRibbonMesh(samples, 0f, 1.0f, 0.06f, 8f);
            Mesh shoulderMesh = BuildRibbonMesh(samples, 0.95f, 1.48f, -0.04f, 6f);

            AssetDatabase.DeleteAsset(RoadMeshPath);
            AssetDatabase.CreateAsset(roadMesh, RoadMeshPath);
            AssetDatabase.DeleteAsset(ShoulderMeshPath);
            AssetDatabase.CreateAsset(shoulderMesh, ShoulderMeshPath);

            var roadGo = new GameObject("HimalayanRoadSurface");
            roadGo.transform.SetParent(parent, false);
            roadGo.layer = LayerMask.NameToLayer("RoadSurface") >= 0 ? LayerMask.NameToLayer("RoadSurface") : 0;
            roadGo.AddComponent<MeshFilter>().sharedMesh = roadMesh;
            var roadMr = roadGo.AddComponent<MeshRenderer>();
            roadMr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_NarrowRoadWornAsphalt.mat")
                                    ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_MountainRoad.mat");
            roadGo.AddComponent<MeshCollider>().sharedMesh = roadMesh;

            var shGo = new GameObject("HimalayanSoftShoulder");
            shGo.transform.SetParent(parent, false);
            shGo.AddComponent<MeshFilter>().sharedMesh = shoulderMesh;
            var shMr = shGo.AddComponent<MeshRenderer>();
            shMr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SoftShoulder.mat");
            shGo.AddComponent<MeshCollider>().sharedMesh = shoulderMesh;
        }

        private static Mesh BuildRibbonMesh(List<RoadSample> samples, float innerFactor, float outerFactor, float yOffset, float uvMeters)
        {
            int n = samples.Count;
            var verts = new Vector3[n * 2];
            var norms = new Vector3[n * 2];
            var uvs = new Vector2[n * 2];
            var tris = new int[(n - 1) * 6];

            float distAccum = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) distAccum += Vector3.Distance(samples[i - 1].Position, samples[i].Position);
                var s = samples[i];
                float w = s.HalfWidth * outerFactor;
                verts[i * 2] = s.Position - s.Right * w + Vector3.up * yOffset;
                verts[i * 2 + 1] = s.Position + s.Right * w + Vector3.up * yOffset;
                norms[i * 2] = Vector3.up;
                norms[i * 2 + 1] = Vector3.up;
                float v = distAccum / uvMeters;
                uvs[i * 2] = new Vector2(0f, v);
                uvs[i * 2 + 1] = new Vector2(1f, v);

                if (i < n - 1)
                {
                    int ti = i * 6;
                    int vi = i * 2;
                    tris[ti] = vi;
                    tris[ti + 1] = vi + 2;
                    tris[ti + 2] = vi + 1;
                    tris[ti + 3] = vi + 1;
                    tris[ti + 4] = vi + 2;
                    tris[ti + 5] = vi + 3;
                }
            }

            var mesh = new Mesh { name = "BugyalRibbonMesh" };
            if (verts.Length > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildGlacialRiverAndFord(Transform parent, List<RoadSample> samples)
        {
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_AnimatedRiverStream.mat")
                           ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_WaterStream.mat");
            var rockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_HimalayanRock.mat");

            var riverRoot = new GameObject("GlacialRiverSystem");
            riverRoot.transform.SetParent(parent, false);

            // 1. Deep valley river running along the right side of Zones 1-3 & 5
            var valleyWater = GameObject.CreatePrimitive(PrimitiveType.Plane);
            valleyWater.name = "AlaknandaValleyRiver";
            valleyWater.transform.SetParent(riverRoot.transform, false);
            valleyWater.transform.position = new Vector3(1120f, 118f, 1020f);
            valleyWater.transform.localScale = new Vector3(160f, 1f, 160f);
            if (waterMat != null) valleyWater.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            UnityEngine.Object.DestroyImmediate(valleyWater.GetComponent<Collider>());

            // 2. Shallow Glacial River Ford crossing right over the road at Zone 4 (t ~ 0.50)
            RoadSample fordCenter = samples[Mathf.RoundToInt(samples.Count * 0.505f)];
            var fordWater = GameObject.CreatePrimitive(PrimitiveType.Plane);
            fordWater.name = "GlacialRiverFordWater";
            fordWater.transform.SetParent(riverRoot.transform, false);
            fordWater.transform.position = fordCenter.Position + Vector3.up * 0.34f;
            fordWater.transform.rotation = Quaternion.LookRotation(fordCenter.Forward, Vector3.up);
            fordWater.transform.localScale = new Vector3(14f, 1f, 3.6f);
            if (waterMat != null) fordWater.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            UnityEngine.Object.DestroyImmediate(fordWater.GetComponent<Collider>());

            // WaterWadingVolume trigger for real vehicle splash & drag physics!
            var wadingGo = new GameObject("RiverFordWadingVolume");
            wadingGo.transform.SetParent(riverRoot.transform, false);
            wadingGo.transform.position = fordCenter.Position + Vector3.up * 0.25f;
            wadingGo.transform.rotation = Quaternion.LookRotation(fordCenter.Forward, Vector3.up);
            var box = wadingGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(26f, 2.5f, 32f);
            wadingGo.AddComponent<WaterCrossingVolume>();

            // Riverbed boulders & stacked stone cairns flanking the crossing (Ref 68k3tm / a2tvpq)
            var rng = new System.Random(4207);
            for (int i = 0; i < 38; i++)
            {
                float side = (i % 2 == 0 ? 1f : -1f) * (6.2f + (float)rng.NextDouble() * 18f);
                float along = ((float)rng.NextDouble() - 0.5f) * 44f;
                Vector3 bPos = fordCenter.Position + fordCenter.Right * side + fordCenter.Forward * along;
                var boulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                boulder.name = $"RiverBoulder_{i}";
                boulder.transform.SetParent(riverRoot.transform, false);
                boulder.transform.position = bPos + Vector3.up * 0.25f;
                float s = 0.7f + (float)rng.NextDouble() * 1.8f;
                boulder.transform.localScale = new Vector3(s * 1.2f, s * 0.75f, s);
                boulder.transform.rotation = Quaternion.Euler((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, 0f);
                if (rockMat != null) boulder.GetComponent<MeshRenderer>().sharedMaterial = rockMat;
                UnityEngine.Object.DestroyImmediate(boulder.GetComponent<Collider>());
            }
        }

        private static void PlaceSixZoneLandmarks(Transform parent, Terrain terrain, List<RoadSample> samples)
        {
            var root = new GameObject("SixZoneLandmarks");
            root.transform.SetParent(parent, false);

            var parapetMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ParapetPillar.mat");
            var barrierMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_CrashBarrier.mat");
            var stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_StoneWall.mat")
                           ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_HimalayanRock.mat");
            var roofMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SlateRoof.mat") ?? barrierMat;
            var woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_TimberWood.mat")
                          ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_DeodarTrunk.mat");
            var cropMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_TerraceCrop.mat")
                          ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_DeodarFoliage.mat");
            var coneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_CautionConeOrange.mat");
            var barMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_CautionBarricadeRedWhite.mat");
            var rockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_HimalayanRock.mat");

            Material[] lungtaMats = new Material[5];
            for (int k = 0; k < 5; k++)
                lungtaMats[k] = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/Mat_Lungta_{k}.mat");

            // A. BRO Yellow-Black Parapets & Silver Crash Barriers along valley edges (Zones 1, 2, 3, 5)
            for (int i = 4; i < samples.Count - 4; i += 6)
            {
                var s = samples[i];
                if ((s.T > 0.44f && s.T < 0.58f) || s.T > 0.78f) continue; // open at river ford & bugyal meadow

                Vector3 pPos = s.Position + s.Right * (s.HalfWidth + 0.55f);
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = $"BRO_Parapet_{i}";
                pillar.transform.SetParent(root.transform, false);
                pillar.transform.position = pPos + Vector3.up * 0.42f;
                pillar.transform.rotation = Quaternion.LookRotation(s.Forward, Vector3.up);
                pillar.transform.localScale = new Vector3(0.45f, 0.85f, 0.72f);
                if (parapetMat != null) pillar.GetComponent<MeshRenderer>().sharedMaterial = parapetMat;

                // Continuous W-beam silver guardrail inside parapets
                if (i + 6 < samples.Count)
                {
                    var sNext = samples[i + 6];
                    Vector3 railA = s.Position + s.Right * (s.HalfWidth + 0.15f) + Vector3.up * 0.55f;
                    Vector3 railB = sNext.Position + sNext.Right * (sNext.HalfWidth + 0.15f) + Vector3.up * 0.55f;
                    float segLen = Vector3.Distance(railA, railB);
                    if (segLen > 0.5f && segLen < 25f)
                    {
                        var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        rail.name = $"BRO_Guardrail_{i}";
                        rail.transform.SetParent(root.transform, false);
                        rail.transform.position = (railA + railB) * 0.5f;
                        rail.transform.rotation = Quaternion.LookRotation((railB - railA).normalized, Vector3.up);
                        rail.transform.localScale = new Vector3(0.10f, 0.26f, segLen);
                        if (barrierMat != null) rail.GetComponent<MeshRenderer>().sharedMaterial = barrierMat;
                        UnityEngine.Object.DestroyImmediate(rail.GetComponent<Collider>());
                    }
                }
            }

            // B. ZONE 1 (t=0.05): Forest Checkpost (Stone Hut + Raised Yellow-Black Boom Barrier + Cones) [Ref g94rn5]
            RoadSample cpSample = samples[Mathf.RoundToInt(samples.Count * 0.05f)];
            BuildPahadiHouse(root.transform, "ForestCheckpostHut", cpSample.Position - cpSample.Right * 6.8f, cpSample.Forward, 4.6f, 3.0f, 5.4f, stoneMat, roofMat);
            // Raised boom barrier post + angled arm
            var boomPost = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            boomPost.name = "CheckpostBarrierPost";
            boomPost.transform.SetParent(root.transform, false);
            boomPost.transform.position = cpSample.Position - cpSample.Right * (cpSample.HalfWidth + 0.6f) + Vector3.up * 0.7f;
            boomPost.transform.localScale = new Vector3(0.24f, 0.7f, 0.24f);
            if (parapetMat != null) boomPost.GetComponent<MeshRenderer>().sharedMaterial = parapetMat;

            var boomArm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boomArm.name = "CheckpostBoomArm";
            boomArm.transform.SetParent(root.transform, false);
            boomArm.transform.position = cpSample.Position - cpSample.Right * 0.6f + Vector3.up * 3.1f;
            boomArm.transform.rotation = Quaternion.LookRotation(cpSample.Forward, Vector3.up) * Quaternion.Euler(0f, 0f, 38f);
            boomArm.transform.localScale = new Vector3(6.2f, 0.14f, 0.14f);
            if (parapetMat != null) boomArm.GetComponent<MeshRenderer>().sharedMaterial = parapetMat;
            UnityEngine.Object.DestroyImmediate(boomArm.GetComponent<Collider>());

            PlaceConeAndBarricade(root.transform, cpSample.Position + cpSample.Right * 2.3f + cpSample.Forward * 3f, cpSample.Forward, coneMat, barMat);

            // C. ZONE 2 (t=0.17..0.25): Kausani Tea Stall & Pahadi Village Terraces [Ref szzo1n, c1onvp]
            RoadSample teaSample = samples[Mathf.RoundToInt(samples.Count * 0.18f)];
            BuildPahadiHouse(root.transform, "KausaniChaiStall", teaSample.Position - teaSample.Right * 6.4f, teaSample.Forward, 3.6f, 2.5f, 4.8f, woodMat, roofMat);
            for (int tStep = 0; tStep < 5; tStep++)
            {
                RoadSample ts = samples[Mathf.RoundToInt(samples.Count * (0.16f + tStep * 0.02f))];
                for (int row = 1; row <= 3; row++)
                {
                    Vector3 hedgePos = ts.Position - ts.Right * (5.5f + row * 4.8f);
                    hedgePos.y = terrain.SampleHeight(hedgePos) + 0.45f;
                    var hedge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    hedge.name = $"TeaTerraceRow_{tStep}_{row}";
                    hedge.transform.SetParent(root.transform, false);
                    hedge.transform.position = hedgePos;
                    hedge.transform.rotation = Quaternion.LookRotation(ts.Forward, Vector3.up);
                    hedge.transform.localScale = new Vector3(2.2f, 0.85f, 16f);
                    if (cropMat != null) hedge.GetComponent<MeshRenderer>().sharedMaterial = cropMat;
                    UnityEngine.Object.DestroyImmediate(hedge.GetComponent<Collider>());
                }
            }
            RoadSample vilSample = samples[Mathf.RoundToInt(samples.Count * 0.24f)];
            BuildPahadiHouse(root.transform, "PahadiVillageHouse_1", vilSample.Position - vilSample.Right * 7.2f, vilSample.Forward, 5.2f, 3.2f, 6.2f, stoneMat, roofMat);
            BuildPahadiHouse(root.transform, "PahadiVillageHouse_2", vilSample.Position - vilSample.Right * 10.5f + vilSample.Forward * 14f, vilSample.Forward, 4.8f, 3.0f, 5.5f, stoneMat, roofMat);

            // D. ZONE 3 (t=0.33..0.41): Hairpin Convex Mirror + BRO Landslide/Sinking Zone [Ref 8stu95, dz5ipf]
            RoadSample hpSample = samples[Mathf.RoundToInt(samples.Count * 0.34f)];
            BuildConvexMirror(root.transform, hpSample.Position + hpSample.Right * (hpSample.HalfWidth + 0.8f), -hpSample.Forward, coneMat, barrierMat);

            RoadSample lsSample = samples[Mathf.RoundToInt(samples.Count * 0.40f)];
            PlaceConeAndBarricade(root.transform, lsSample.Position - lsSample.Right * 2.2f, lsSample.Forward, coneMat, barMat);
            PlaceConeAndBarricade(root.transform, lsSample.Position + lsSample.Right * 2.4f + lsSample.Forward * 10f, lsSample.Forward, coneMat, barMat);

            // E. ZONE 4 (t=0.49) & ZONE 6 (t=0.84): Prayer Flag Gateways + Stacked Stone Cairns [Ref 68k3tm, 4h35j8]
            RoadSample fordEntry = samples[Mathf.RoundToInt(samples.Count * 0.485f)];
            BuildStoneCairn(root.transform, "FordCairn_1", fordEntry.Position + fordEntry.Right * 5.2f, rockMat);
            BuildPrayerFlagArch(root.transform, "FordPrayerFlags", fordEntry.Position, fordEntry.Right, fordEntry.HalfWidth + 1.8f, woodMat, lungtaMats);

            RoadSample bugyalGate = samples[Mathf.RoundToInt(samples.Count * 0.84f)];
            BuildPrayerFlagArch(root.transform, "BugyalPrayerFlagArch", bugyalGate.Position, bugyalGate.Right, bugyalGate.HalfWidth + 2.0f, woodMat, lungtaMats);
            BuildStoneCairn(root.transform, "BugyalCairn_L", bugyalGate.Position - bugyalGate.Right * 5.8f + bugyalGate.Forward * 4f, rockMat);
            BuildStoneCairn(root.transform, "BugyalCairn_R", bugyalGate.Position + bugyalGate.Right * 5.8f - bugyalGate.Forward * 3f, rockMat);

            // F. ZONE 6 Horizon: Towering Faceted Snow-Capped Himalayan Peaks (Nanda Devi / Chaukhamba skyline) [Ref 4h35j8]
            BuildSnowPeakSkyline(root.transform, samples[samples.Count - 1].Position, samples[samples.Count - 1].Forward);
        }

        private static void BuildPahadiHouse(Transform parent, string name, Vector3 pos, Vector3 fwd, float w, float h, float l, Material wallMat, Material roofMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
            body.transform.localScale = new Vector3(w, h, l);
            if (wallMat != null) body.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.transform.SetParent(go.transform, false);
            roof.transform.localPosition = new Vector3(0f, h + 0.35f, 0f);
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            roof.transform.localScale = new Vector3(w + 0.7f, 0.25f, l + 0.7f);
            if (roofMat != null) roof.GetComponent<MeshRenderer>().sharedMaterial = roofMat;
            UnityEngine.Object.DestroyImmediate(roof.GetComponent<Collider>());
        }

        private static void BuildConvexMirror(Transform parent, Vector3 pos, Vector3 faceDir, Material rimMat, Material metalMat)
        {
            var go = new GameObject("HairpinConvexMirror");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(faceDir, Vector3.up);

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.SetParent(go.transform, false);
            pole.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            pole.transform.localScale = new Vector3(0.12f, 1.5f, 0.12f);
            if (metalMat != null) pole.GetComponent<MeshRenderer>().sharedMaterial = metalMat;

            var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.transform.SetParent(go.transform, false);
            rim.transform.localPosition = new Vector3(0f, 2.85f, 0f);
            rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rim.transform.localScale = new Vector3(1.15f, 0.08f, 1.15f);
            if (rimMat != null) rim.GetComponent<MeshRenderer>().sharedMaterial = rimMat;

            var mirror = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mirror.transform.SetParent(go.transform, false);
            mirror.transform.localPosition = new Vector3(0f, 2.85f, 0.04f);
            mirror.transform.localScale = new Vector3(0.95f, 0.95f, 0.22f);
            if (metalMat != null) mirror.GetComponent<MeshRenderer>().sharedMaterial = metalMat;
            UnityEngine.Object.DestroyImmediate(mirror.GetComponent<Collider>());
        }

        private static void PlaceConeAndBarricade(Transform parent, Vector3 pos, Vector3 fwd, Material coneMat, Material barMat)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = "BRO_RoadBarricade";
            bar.transform.SetParent(parent, false);
            bar.transform.position = pos + Vector3.up * 0.55f;
            bar.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            bar.transform.localScale = new Vector3(1.8f, 0.9f, 0.18f);
            if (barMat != null) bar.GetComponent<MeshRenderer>().sharedMaterial = barMat;

            for (int c = -1; c <= 1; c += 2)
            {
                var cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cone.name = "TrafficCone";
                cone.transform.SetParent(parent, false);
                cone.transform.position = pos + fwd * (c * 1.4f) + Vector3.up * 0.35f;
                cone.transform.localScale = new Vector3(0.32f, 0.35f, 0.32f);
                if (coneMat != null) cone.GetComponent<MeshRenderer>().sharedMaterial = coneMat;
                UnityEngine.Object.DestroyImmediate(cone.GetComponent<Collider>());
            }
        }

        private static void BuildStoneCairn(Transform parent, string name, Vector3 pos, Material rockMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            float y = 0.22f;
            for (int i = 0; i < 5; i++)
            {
                float s = 0.95f - i * 0.16f;
                var st = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                st.transform.SetParent(go.transform, false);
                st.transform.localPosition = new Vector3(0f, y, 0f);
                st.transform.localScale = new Vector3(s * 1.25f, s * 0.42f, s * 1.1f);
                if (rockMat != null) st.GetComponent<MeshRenderer>().sharedMaterial = rockMat;
                UnityEngine.Object.DestroyImmediate(st.GetComponent<Collider>());
                y += s * 0.36f;
            }
        }

        private static void BuildPrayerFlagArch(Transform parent, string name, Vector3 center, Vector3 right, float halfSpan, Material woodMat, Material[] lungtaMats)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            for (int side = -1; side <= 1; side += 2)
            {
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.transform.SetParent(go.transform, false);
                pole.transform.position = center + right * (side * halfSpan) + Vector3.up * 2.4f;
                pole.transform.localScale = new Vector3(0.18f, 2.4f, 0.18f);
                if (woodMat != null) pole.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
            }

            int flagCount = 12;
            for (int i = 0; i < flagCount; i++)
            {
                float frac = (float)(i + 0.5f) / flagCount;
                float xOff = Mathf.Lerp(-halfSpan + 0.4f, halfSpan - 0.4f, frac);
                float sag = Mathf.Sin(frac * Mathf.PI) * 0.65f;
                var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
                flag.transform.SetParent(go.transform, false);
                flag.transform.position = center + right * xOff + Vector3.up * (4.35f - sag);
                flag.transform.rotation = Quaternion.LookRotation(Vector3.Cross(right, Vector3.up), Vector3.up);
                flag.transform.localScale = new Vector3(0.55f, 0.48f, 0.04f);
                var m = lungtaMats[i % lungtaMats.Length];
                if (m != null) flag.GetComponent<MeshRenderer>().sharedMaterial = m;
                UnityEngine.Object.DestroyImmediate(flag.GetComponent<Collider>());
            }
        }

        private static void BuildSnowPeakSkyline(Transform parent, Vector3 summitPos, Vector3 summitFwd)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var snowPeakMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_BugyalSnowPeak.mat");
            if (snowPeakMat == null)
            {
                snowPeakMat = new Material(urpLit);
                AssetDatabase.CreateAsset(snowPeakMat, "Assets/_Project/Materials/Mat_BugyalSnowPeak.mat");
            }
            var snowTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Terrain/Terrain_Snow.png");
            if (snowTex != null) snowPeakMat.SetTexture("_BaseMap", snowTex);
            snowPeakMat.SetColor("_BaseColor", new Color(0.92f, 0.96f, 1.0f, 1f));
            snowPeakMat.SetFloat("_Smoothness", 0.14f);
            EditorUtility.SetDirty(snowPeakMat);

            Vector3 flatFwd = new Vector3(summitFwd.x, 0f, summitFwd.z).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;

            (float fwdDist, float rightDist, float height, float width)[] peaks =
            {
                (380f, 0f, 240f, 260f),
                (440f, -210f, 200f, 230f),
                (420f, 220f, 215f, 240f),
                (520f, -380f, 175f, 210f),
                (510f, 390f, 185f, 220f)
            };

            for (int i = 0; i < peaks.Length; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = $"HimalayanSnowPeak_{i + 1}";
                p.transform.SetParent(parent, false);
                p.transform.position = summitPos + flatFwd * peaks[i].fwdDist + right * peaks[i].rightDist + Vector3.up * (peaks[i].height * 0.25f);
                p.transform.rotation = Quaternion.Euler(28f, 45f + i * 19f, 45f);
                p.transform.localScale = new Vector3(peaks[i].width, peaks[i].height, peaks[i].width * 0.85f);
                p.GetComponent<MeshRenderer>().sharedMaterial = snowPeakMat;
                UnityEngine.Object.DestroyImmediate(p.GetComponent<Collider>());
            }
        }

        private static void PopulateValleyFoliage(Terrain terrain, List<RoadSample> samples)
        {
            var pinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/GeneratedMeshes/Trees/DeodarPine_Terrain.prefab")
                             ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/DeodarPine.prefab");
            var buranshPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/GeneratedMeshes/Trees/BuranshTree_Terrain.prefab");
            var plantPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/GeneratedMeshes/Trees/WildCliffPlant_Card.prefab");
            var rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/GeneratedMeshes/Trees/CliffRockOutcrop_Terrain.prefab");

            var protos = new List<TreePrototype>();
            if (pinePrefab != null) protos.Add(new TreePrototype { prefab = pinePrefab });
            if (buranshPrefab != null) protos.Add(new TreePrototype { prefab = buranshPrefab });
            if (plantPrefab != null) protos.Add(new TreePrototype { prefab = plantPrefab });
            if (rockPrefab != null) protos.Add(new TreePrototype { prefab = rockPrefab });
            if (protos.Count == 0) return;

            terrain.terrainData.treePrototypes = protos.ToArray();
            var instances = new List<TreeInstance>(2600);
            var rng = new System.Random(20261207);
            Vector3 tSize = terrain.terrainData.size;

            for (int i = 0; i < samples.Count; i += 2)
            {
                var s = samples[i];
                // Keep Zone 6 Bugyal Meadow open (only distant pines on upper ridges!)
                int count = s.T > 0.78f ? 2 : (s.T < 0.16f ? 8 : 5);
                for (int k = 0; k < count; k++)
                {
                    float side = (rng.NextDouble() < 0.55) ? -1f : 1f;
                    float minOffset = s.T > 0.78f ? 42f : (s.HalfWidth + 6.5f);
                    float maxOffset = s.T > 0.78f ? 140f : 115f;
                    float offset = minOffset + (float)rng.NextDouble() * (maxOffset - minOffset);

                    Vector3 wp = s.Position + s.Right * (side * offset) + s.Forward * ((float)(rng.NextDouble() - 0.5) * 12f);
                    float nx = wp.x / tSize.x;
                    float nz = wp.z / tSize.z;
                    if (nx <= 0.02f || nx >= 0.98f || nz <= 0.02f || nz >= 0.98f) continue;

                    // Guarantee tree never overlaps ANY curve, hairpin, or river ford on the entire route!
                    bool tooCloseToRoad = false;
                    for (int j = 0; j < samples.Count; j += 2)
                    {
                        float dx = wp.x - samples[j].Position.x;
                        float dz = wp.z - samples[j].Position.z;
                        float clear = samples[j].HalfWidth + 6.5f;
                        if (dx * dx + dz * dz < clear * clear)
                        {
                            tooCloseToRoad = true;
                            break;
                        }
                    }
                    if (tooCloseToRoad) continue;

                    float hNorm = terrain.terrainData.GetInterpolatedHeight(nx, nz) / tSize.y;
                    int protoIdx = 0;
                    if (protos.Count >= 4 && s.T > 0.55f && s.T < 0.78f && rng.NextDouble() < 0.35) protoIdx = 3; // rock outcrop
                    else if (protos.Count >= 3 && offset < 22f && rng.NextDouble() < 0.38) protoIdx = 2;          // wild cliff plant
                    else if (protos.Count >= 2 && rng.NextDouble() < 0.14) protoIdx = 1;                         // buransh tree

                    float scale = 0.75f + (float)rng.NextDouble() * 0.75f;
                    instances.Add(new TreeInstance
                    {
                        position = new Vector3(nx, hNorm, nz),
                        widthScale = scale,
                        heightScale = scale * (0.9f + (float)rng.NextDouble() * 0.3f),
                        rotation = (float)(rng.NextDouble() * Math.PI * 2.0),
                        prototypeIndex = protoIdx,
                        color = Color.white,
                        lightmapColor = Color.white
                    });
                }
            }

            terrain.terrainData.treeInstances = instances.ToArray();
        }

        private static void SetupGameplaySystems(Transform roadRoot, Terrain terrain, SplineContainer splineContainer, List<Vector3> waypoints, List<RoadSample> samples)
        {
            // 1. Spawn player TharCar at route start
            var tharPrefab = Resources.Load<GameObject>("Vehicles/TharCar");
            CarController car = null;
            if (tharPrefab != null)
            {
                Vector3 startPos = samples[2].Position + Vector3.up * 0.65f;
                Quaternion startRot = Quaternion.LookRotation(samples[2].Forward, Vector3.up);
                var carGo = (GameObject)PrefabUtility.InstantiatePrefab(tharPrefab);
                carGo.name = "TharCar";
                carGo.tag = "Player";
                carGo.transform.position = startPos;
                carGo.transform.rotation = startRot;
                car = carGo.GetComponent<CarController>();
                if (carGo.GetComponent<CarContactShadow>() == null) carGo.AddComponent<CarContactShadow>();
            }

            // 2. CameraManager (CHASE + FPV only, HDR + PostFX + FXAA)
            var cam = Camera.main;
            if (cam == null)
            {
                var cGo = new GameObject("Main Camera");
                cGo.tag = "MainCamera";
                cam = cGo.AddComponent<Camera>();
                cGo.AddComponent<AudioListener>();
            }
            var chaseRig = cam.gameObject.AddComponent<ChaseCameraController>();
            var fpvRig = cam.gameObject.AddComponent<FixedAnchorCameraRig>();
            var camMgr = cam.gameObject.AddComponent<CameraManager>();
            var soCam = new SerializedObject(camMgr);
            soCam.FindProperty("targetCar").objectReferenceValue = car;
            var modesProp = soCam.FindProperty("modes");
            modesProp.arraySize = 2;
            modesProp.GetArrayElementAtIndex(0).FindPropertyRelative("displayName").stringValue = "CHASE";
            modesProp.GetArrayElementAtIndex(0).FindPropertyRelative("rigBehaviour").objectReferenceValue = chaseRig;
            modesProp.GetArrayElementAtIndex(1).FindPropertyRelative("displayName").stringValue = "FPV";
            modesProp.GetArrayElementAtIndex(1).FindPropertyRelative("rigBehaviour").objectReferenceValue = fpvRig;
            soCam.ApplyModifiedPropertiesWithoutUndo();

            // 3. Modern HillDriveCanvas.prefab
            var canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/HillDriveCanvas.prefab");
            GameObject canvasGo = canvasPrefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(canvasPrefab) : null;
            if (canvasGo != null) canvasGo.name = "HillDriveCanvas";

            // 4. RouteProgressManager + Weather + Quality + PlayerVehicleSpawner
            var mgrGo = new GameObject("GameplayManagers");
            var progress = mgrGo.AddComponent<RouteProgressManager>();
            var soProg = new SerializedObject(progress);
            soProg.FindProperty("car").objectReferenceValue = car;
            soProg.FindProperty("roadSpline").objectReferenceValue = splineContainer;
            soProg.ApplyModifiedPropertiesWithoutUndo();

            var weather = mgrGo.AddComponent<WeatherAndAtmosphereController>();
            var quality = mgrGo.AddComponent<QualityPresetController>();
            mgrGo.AddComponent<PlayerVehicleSpawner>();

            // 5. Modern Traffic System: RoadData + PassingBayRegistry + EncounterDirector!
            var trafficGo = new GameObject("ModernTrafficSystem");
            var roadData = trafficGo.AddComponent<RoadData>();
            var soRd = new SerializedObject(roadData);
            var rdSpline = soRd.FindProperty("roadSpline");
            if (rdSpline != null) rdSpline.objectReferenceValue = splineContainer;
            var rdTer = soRd.FindProperty("mountainTerrain");
            if (rdTer != null) rdTer.objectReferenceValue = terrain;
            soRd.ApplyModifiedPropertiesWithoutUndo();
            roadData.AutoGeneratePassingBays();

            trafficGo.AddComponent<PassingBayRegistry>();
            trafficGo.AddComponent<EncounterDirector>();

            // 6. FuelJerrycan pickups (3 along the 3.6 km route)
            var fuelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/FuelJerrycan.prefab");
            if (fuelPrefab != null)
            {
                var fuelRoot = new GameObject("FuelPickups");
                float[] fuelTs = { 0.26f, 0.55f, 0.82f };
                for (int i = 0; i < fuelTs.Length; i++)
                {
                    var fs = samples[Mathf.RoundToInt(samples.Count * fuelTs[i])];
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(fuelPrefab);
                    inst.name = $"FuelJerrycan_{i + 1}";
                    inst.transform.SetParent(fuelRoot.transform, true);
                    inst.transform.position = fs.Position + fs.Right * 2.0f + Vector3.up * 0.45f;
                    inst.transform.rotation = Quaternion.LookRotation(fs.Forward, Vector3.up);
                }
            }

            // 7. Wire HUD & Input references
            if (canvasGo != null)
            {
                var hud = canvasGo.GetComponentInChildren<DriveHudController>(true);
                var inp = canvasGo.GetComponentInChildren<CarInputProvider>(true);
                if (hud != null)
                {
                    var so = new SerializedObject(hud);
                    SetRef(so, "car", car);
                    SetRef(so, "progressManager", progress);
                    SetRef(so, "weatherController", weather);
                    SetRef(so, "cameraManager", camMgr);
                    SetRef(so, "inputProvider", inp);
                    SetRef(so, "qualityController", quality);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                if (inp != null)
                {
                    var so = new SerializedObject(inp);
                    SetRef(so, "targetCar", car);
                    SetRef(so, "cameraManager", camMgr);
                    SetRef(so, "weatherController", weather);
                    SetRef(so, "hudController", hud);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void ConfigureGraphicsAndAtmosphere()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Terrain/HillDriveVolumeProfile.asset");
            if (profile != null)
            {
                var volGo = new GameObject("GlobalPostProcessVolume");
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 10f;
                vol.sharedProfile = profile;
            }

            var probeGo = new GameObject("HimalayanSkyReflectionProbe");
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(1000f, 300f, 1000f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = 0;
            probe.size = new Vector3(20000f, 5000f, 20000f);
            probe.resolution = 128;

            foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                cam.allowHDR = true;
                var uac = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                uac.renderPostProcessing = true;
                uac.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                uac.renderShadows = true;
            }

            var skyDay = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkyDay.mat");
            if (skyDay != null) RenderSettings.skybox = skyDay;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.86f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.84f, 0.87f, 0.90f);
            RenderSettings.ambientGroundColor = new Color(0.46f, 0.43f, 0.38f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.70f, 0.82f, 0.94f);
            RenderSettings.fogDensity = 0.00055f;

            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.type != LightType.Directional) continue;
                l.transform.rotation = Quaternion.Euler(50f, -52f, 0f);
                l.color = new Color(1.0f, 0.97f, 0.90f);
                l.intensity = 1.85f;
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.56f;
                l.shadowBias = 0.04f;
                l.shadowNormalBias = 0.35f;
                break;
            }
        }

        private static void EnsureSceneInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
                if (s.path == ScenePath) return;
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void SetRef(SerializedObject so, string prop, UnityEngine.Object val)
        {
            var p = so.FindProperty(prop);
            if (p != null && val != null) p.objectReferenceValue = val;
        }
    }
}
#endif
