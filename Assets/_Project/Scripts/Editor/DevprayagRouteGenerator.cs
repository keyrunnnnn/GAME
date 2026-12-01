using System;
using System.Collections.Generic;
using System.IO;
using HillDrive.Gameplay;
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
    /// Builds a brand-new playable Himalayan map (DevprayagRoute.unity) modeled directly
    /// after the D:\Unity\Assets\Images Routes look-dev references:
    /// - Natural 35-55 deg terraced/cut slopes (no 90-deg stretched walls)
    /// - Terracotta cut-cliff + 3D rock outcrops + BRO yellow-black parapets + silver guardrails
    /// - Wide turquoise Alaknanda river gorge + boulders + shallow river crossing
    /// - Hairpin switchbacks with convex mirror, narrow steel truss bridge, forest checkpost, and snowy summit
    /// </summary>
    public static class DevprayagRouteGenerator
    {
        public const string ScenePath = "Assets/_Project/Scenes/DevprayagRoute.unity";
        private const string AssetDir = "Assets/_Project/Terrain/Devprayag";
        private const string TerrainDataPath = AssetDir + "/DevprayagTerrainData.asset";
        private const string RoadMeshPath = AssetDir + "/DevprayagRoadMesh.asset";
        private const string ShoulderMeshPath = AssetDir + "/DevprayagShoulderMesh.asset";

        private struct RoadSample
        {
            public Vector3 Position;
            public Vector3 Forward;
            public Vector3 Right;
            public float HalfWidth;
            public float T;
        }

        [MenuItem("HillDrive/Environment/Build Devprayag Reference Map")]
        public static void BuildDevprayagMap()
        {
            if (!AssetDatabase.IsValidFolder(AssetDir))
                AssetDatabase.CreateFolder("Assets/_Project/Terrain", "Devprayag");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);

            // 1. Build 3.2 km scenic Himalayan spline route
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
            int sampleCount = Mathf.Max(500, Mathf.CeilToInt(totalLength / 2.5f));
            List<RoadSample> samples = SampleSpline(spline, sampleCount);

            // 2. Sculpt natural 35-55 deg Himalayan valley terrain (no vertical wall stretching)
            Terrain terrain = CreateSculptedValleyTerrain(samples, spline);

            // 3. Build road & soft shoulder meshes using our BRO asphalt & soil materials
            BuildRoadAndShoulder(roadRoot.transform, samples);

            // 4. Build vibrant turquoise river + riverbed boulders
            BuildTurquoiseRiver(roadRoot.transform);

            // 5. Place BRO yellow-black parapets, silver guardrails, hairpin convex mirror, steel truss bridge, checkpost & signs
            PlaceRoadsideStructures(roadRoot.transform, terrain, spline, samples);

            // 6. Populate GPU-instanced pines, Buransh trees, wild cliff plants, rock outcrops & river boulders
            PopulateFoliageAndRocks(terrain, samples);
            UttarakhandVisualEnhancer.PlaceBroSignBoards(splineContainer);

            // 7. Car, HUD, Camera & RouteProgressManager
            CarAndUiBuilder.BuildCarUiAndCamera();
            SetupRouteProgressAndLayers(waypoints);
            ConfigureReferenceAtmosphere();

            // Clean up any stray cameras
            foreach (var c in Camera.allCameras)
            {
                if (c != Camera.main && c.name != "Main Camera")
                    UnityEngine.Object.DestroyImmediate(c.gameObject);
            }

            LayerSetupUtility.SetupLayersAndMatrix();
            EnsureSceneInBuildSettings();

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log($"[HD/Env] Built DevprayagRoute.unity ({totalLength:F0}m, trees={terrain.terrainData.treeInstanceCount})");
        }

        private static List<Vector3> BuildRouteWaypoints()
        {
            // Terrain is 1800 x 1800. River gorge runs roughly along X=950..1150 at Y=16.
            // Road hugs the left hillside (Y=42..145) overlooking the river on the right (+right).
            return new List<Vector3>
            {
                // Section 1 (0-25%): River gorge highway (5bgbsg / najlq4)
                new Vector3(320, 46, 240),
                new Vector3(440, 50, 310),
                new Vector3(560, 55, 390),
                new Vector3(670, 62, 490),
                new Vector3(760, 68, 600),
                new Vector3(830, 74, 710),

                // Section 2 (25-40%): Hairpin switchbacks with convex mirror (8stu95)
                new Vector3(870, 82, 810),
                new Vector3(810, 89, 865),
                new Vector3(735, 95, 845),
                new Vector3(725, 102, 915),
                new Vector3(800, 108, 975),

                // Section 3 (40-55%): Approach & Narrow Steel Truss Bridge over gorge (dduk2u)
                new Vector3(890, 110, 1040),
                new Vector3(980, 110, 1100), // Bridge segment
                new Vector3(1065, 110, 1155),

                // Section 4 (55-70%): Descent to shallow river/nala crossing (68k3tm / a2tvpq)
                new Vector3(1140, 98, 1210),
                new Vector3(1190, 84, 1265),
                new Vector3(1210, 78, 1320), // Shallow stream ford

                // Section 5 (70-85%): Lush Deodar Forest & Checkpost (oilzwm / g94rn5)
                new Vector3(1245, 92, 1395),
                new Vector3(1290, 108, 1465),
                new Vector3(1355, 122, 1525),

                // Section 6 (85-100%): High-altitude alpine ridge & snowy peaks view (4h35j8 / 6tr3cd)
                new Vector3(1430, 136, 1575),
                new Vector3(1510, 148, 1620),
                new Vector3(1590, 158, 1660)
            };
        }

        private static List<RoadSample> SampleSpline(Spline spline, int count)
        {
            var list = new List<RoadSample>(count + 1);
            for (int i = 0; i <= count; i++)
            {
                float t = (float)i / count;
                SplineUtility.Evaluate(spline, t, out var pos, out var tan, out _);
                Vector3 fwd = ((Vector3)tan).normalized;
                Vector3 flatFwd = new Vector3(fwd.x, 0f, fwd.z).normalized;
                Vector3 right = new Vector3(flatFwd.z, 0f, -flatFwd.x);
                list.Add(new RoadSample
                {
                    Position = (Vector3)pos,
                    Forward = fwd,
                    Right = right,
                    HalfWidth = 3.85f,
                    T = t
                });
            }
            return list;
        }

        private static Terrain CreateSculptedValleyTerrain(List<RoadSample> samples, Spline spline)
        {
            var td = new TerrainData
            {
                heightmapResolution = 513,
                alphamapResolution = 512,
                size = new Vector3(1800f, 380f, 1800f)
            };

            // Reuse existing TerrainLayers (Grass, Rock, Soil, Snow)
            td.terrainLayers = new[]
            {
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Project/Terrain/Layer_Grass.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Project/Terrain/Layer_Rock.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Project/Terrain/Layer_Soil.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Project/Terrain/Layer_Snow.terrainlayer")
            };

            int res = td.heightmapResolution;
            float[,] heights = new float[res, res];

            // Precompute fast spatial lookup from grid cell to nearest road sample
            for (int gz = 0; gz < res; gz++)
            {
                float wz = ((float)gz / (res - 1)) * 1800f;
                for (int gx = 0; gx < res; gx++)
                {
                    float wx = ((float)gx / (res - 1)) * 1800f;

                    float bestDistSq = float.MaxValue;
                    RoadSample nearest = samples[0];
                    for (int s = 0; s < samples.Count; s += 2)
                    {
                        float dx = wx - samples[s].Position.x;
                        float dz = wz - samples[s].Position.z;
                        float d2 = dx * dx + dz * dz;
                        if (d2 < bestDistSq)
                        {
                            bestDistSq = d2;
                            nearest = samples[s];
                        }
                    }

                    float dist = Mathf.Sqrt(bestDistSq);
                    Vector3 toPt = new Vector3(wx - nearest.Position.x, 0f, wz - nearest.Position.z);
                    float signedRight = Vector3.Dot(toPt, nearest.Right); // + = valley/river, - = left cliff

                    // Multi-octave organic mountain noise
                    float n1 = Mathf.PerlinNoise(wx * 0.0045f, wz * 0.0045f);
                    float n2 = Mathf.PerlinNoise(wx * 0.016f + 13.7f, wz * 0.016f + 7.1f);
                    float n3 = Mathf.PerlinNoise(wx * 0.045f, wz * 0.045f);

                    float targetY;
                    // Bridge gorge cutout around t=0.45..0.52
                    bool inBridgeGorge = nearest.T > 0.44f && nearest.T < 0.52f;

                    if (inBridgeGorge && Mathf.Abs(signedRight) < 35f)
                    {
                        targetY = 14f + n2 * 4f; // Deep gorge under steel bridge
                    }
                    else if (dist < 4.4f)
                    {
                        targetY = nearest.Position.y - 0.12f; // Roadbed
                    }
                    else if (signedRight < 0f)
                    {
                        // Left hillside: smooth ramp starting at 0m jump from roadbed (no vertical wall!)
                        float dLeft = Mathf.Abs(signedRight) - 4.4f;
                        float blend = Mathf.Clamp01(dLeft / 26f);
                        float step = Mathf.Floor(dLeft / 18f) * 1.2f * blend;
                        targetY = nearest.Position.y - 0.12f + dLeft * 0.52f + step + (n1 * 16f + n2 * 4.5f + n3 * 1.4f) * blend;
                    }
                    else
                    {
                        // Right side: slopes down to wide river gorge (y=15m), then rises as far mountain!
                        float dRight = signedRight - 4.4f;
                        if (dRight < 52f)
                        {
                            float tDrop = Mathf.Clamp01(dRight / 48f);
                            float riverFloor = 15.2f + n2 * 1.4f;
                            targetY = Mathf.Lerp(nearest.Position.y - 0.5f, riverFloor, Mathf.SmoothStep(0f, 1f, tDrop));
                        }
                        else if (dRight < 95f)
                        {
                            targetY = 14.8f + n2 * 1.8f; // Wide river channel
                        }
                        else
                        {
                            float dFar = dRight - 95f;
                            targetY = 16f + dFar * 0.68f + (n1 * 38f + n2 * 10f); // Far mountain
                        }
                    }

                    // Distant majestic backdrop peaks around outer edges
                    float edgeFactor = Mathf.Max(
                        Mathf.InverseLerp(1350f, 1780f, wx),
                        Mathf.InverseLerp(1350f, 1780f, wz)
                    );
                    targetY += edgeFactor * (95f + n1 * 70f);

                    heights[gz, gx] = Mathf.Clamp01(targetY / 380f);
                }
            }

            td.SetHeights(0, 0, heights);

            // Paint alphamaps by slope, height & biome
            int aw = td.alphamapWidth;
            int ah = td.alphamapHeight;
            float[,,] alpha = new float[ah, aw, 4];

            for (int az = 0; az < ah; az++)
            {
                float wz = ((float)az / (ah - 1)) * 1800f;
                float nz = (float)az / (ah - 1);
                for (int ax = 0; ax < aw; ax++)
                {
                    float wx = ((float)ax / (aw - 1)) * 1800f;
                    float nx = (float)ax / (aw - 1);

                    float wy = td.GetInterpolatedHeight(nx, nz);
                    float steepness = td.GetSteepness(nx, nz);

                    float grass = 0f, rock = 0f, soil = 0f, snow = 0f;

                    if (wy > 215f && steepness < 45f)
                    {
                        snow = 0.85f;
                        rock = 0.15f;
                    }
                    else if (steepness > 42f)
                    {
                        rock = 0.72f;
                        soil = 0.28f;
                    }
                    else if (steepness > 26f || wy < 22f)
                    {
                        soil = 0.78f;
                        rock = 0.22f;
                    }
                    else
                    {
                        grass = 0.80f;
                        soil = 0.20f;
                    }

                    alpha[az, ax, 0] = grass;
                    alpha[az, ax, 1] = rock;
                    alpha[az, ax, 2] = soil;
                    alpha[az, ax, 3] = snow;
                }
            }
            td.SetAlphamaps(0, 0, alpha);

            AssetDatabase.DeleteAsset(TerrainDataPath);
            AssetDatabase.CreateAsset(td, TerrainDataPath);
            GameObject terrainGo = Terrain.CreateTerrainGameObject(td);
            terrainGo.name = "DevprayagTerrain";
            terrainGo.layer = 10; // Terrain layer
            return terrainGo.GetComponent<Terrain>();
        }

        private static void BuildRoadAndShoulder(Transform parent, List<RoadSample> samples)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            var sVerts = new List<Vector3>();
            var sUvs = new List<Vector2>();
            var sTris = new List<int>();

            float distAcc = 0f;
            for (int i = 0; i < samples.Count; i++)
            {
                var s = samples[i];
                if (i > 0) distAcc += Vector3.Distance(samples[i - 1].Position, s.Position);
                float vCoord = distAcc * 0.12f;

                Vector3 pL = s.Position - s.Right * s.HalfWidth + Vector3.up * 0.06f;
                Vector3 pR = s.Position + s.Right * s.HalfWidth + Vector3.up * 0.06f;
                verts.Add(pL);
                verts.Add(pR);
                uvs.Add(new Vector2(0f, vCoord));
                uvs.Add(new Vector2(1f, vCoord));

                // Wider gravel shoulders
                Vector3 shL = s.Position - s.Right * (s.HalfWidth + 1.8f) - Vector3.up * 0.05f;
                Vector3 shR = s.Position + s.Right * (s.HalfWidth + 1.8f) - Vector3.up * 0.05f;
                sVerts.Add(shL);
                sVerts.Add(shR);
                sUvs.Add(new Vector2(0f, vCoord));
                sUvs.Add(new Vector2(1f, vCoord));

                if (i < samples.Count - 1)
                {
                    int b = i * 2;
                    tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                    tris.Add(b + 1); tris.Add(b + 2); tris.Add(b + 3);

                    sTris.Add(b); sTris.Add(b + 2); sTris.Add(b + 1);
                    sTris.Add(b + 1); sTris.Add(b + 2); sTris.Add(b + 3);
                }
            }

            Mesh roadMesh = new Mesh { name = "DevprayagRoadMesh" };
            roadMesh.SetVertices(verts);
            roadMesh.SetUVs(0, uvs);
            roadMesh.SetTriangles(tris, 0);
            roadMesh.RecalculateNormals();
            roadMesh.RecalculateBounds();
            AssetDatabase.DeleteAsset(RoadMeshPath);
            AssetDatabase.CreateAsset(roadMesh, RoadMeshPath);

            var roadGo = new GameObject("MountainRoadMesh");
            roadGo.transform.SetParent(parent, false);
            roadGo.layer = 11; // RoadSurface
            roadGo.AddComponent<MeshFilter>().sharedMesh = roadMesh;
            var rmr = roadGo.AddComponent<MeshRenderer>();
            rmr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_NarrowRoadWornAsphalt.mat");
            var rmc = roadGo.AddComponent<MeshCollider>();
            rmc.sharedMesh = roadMesh;
            rmc.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/_Project/Materials/PhysicMaterial_PavedAsphalt.physicMaterial");

            Mesh shMesh = new Mesh { name = "DevprayagShoulderMesh" };
            shMesh.SetVertices(sVerts);
            shMesh.SetUVs(0, sUvs);
            shMesh.SetTriangles(sTris, 0);
            shMesh.RecalculateNormals();
            shMesh.RecalculateBounds();
            AssetDatabase.DeleteAsset(ShoulderMeshPath);
            AssetDatabase.CreateAsset(shMesh, ShoulderMeshPath);

            var shGo = new GameObject("MountainRoad_SoftShoulders");
            shGo.transform.SetParent(parent, false);
            shGo.layer = 11;
            shGo.AddComponent<MeshFilter>().sharedMesh = shMesh;
            var smr = shGo.AddComponent<MeshRenderer>();
            smr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SoftShoulder.mat");
            var smc = shGo.AddComponent<MeshCollider>();
            smc.sharedMesh = shMesh;
            smc.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/_Project/Materials/PhysicMaterial_SoftShoulder.physicMaterial");
        }

        private static void BuildTurquoiseRiver(Transform parent)
        {
            var river = GameObject.CreatePrimitive(PrimitiveType.Plane);
            river.name = "AlaknandaRiver_Water";
            UnityEngine.Object.DestroyImmediate(river.GetComponent<Collider>());
            river.transform.SetParent(parent, false);
            river.transform.position = new Vector3(1050f, 16.0f, 920f);
            river.transform.localScale = new Vector3(140f, 1f, 160f);
            var mr = river.GetComponent<MeshRenderer>();
            mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_NainiLakeWater.mat");
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void PlaceRoadsideStructures(Transform parent, Terrain terrain, Spline spline, List<RoadSample> samples)
        {
            GameObject parapetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/StoneParapetWall.prefab");
            GameObject barrierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/CrashBarrier.prefab");
            GameObject milestonePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/KilometerMilestone.prefab");
            GameObject prayerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/PrayerFlagString.prefab");
            GameObject cottagePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/PahadiCottage.prefab");

            var propsRoot = new GameObject("RoadsideProps");
            propsRoot.transform.SetParent(parent, false);

            // Parapets & guardrails along outer cliff edge (+right)
            for (int i = 4; i < samples.Count - 4; i += 4)
            {
                var s = samples[i];
                if (s.T > 0.44f && s.T < 0.52f) continue; // Bridge section has its own truss

                Vector3 edgePos = s.Position + s.Right * (s.HalfWidth + 0.65f);
                Quaternion rot = Quaternion.LookRotation(s.Forward, Vector3.up);

                if (parapetPrefab != null && (i % 8 == 0))
                {
                    var p = (GameObject)PrefabUtility.InstantiatePrefab(parapetPrefab, propsRoot.transform);
                    p.transform.SetPositionAndRotation(edgePos, Quaternion.LookRotation(s.Right, Vector3.up));
                }
                else if (barrierPrefab != null)
                {
                    var b = (GameObject)PrefabUtility.InstantiatePrefab(barrierPrefab, propsRoot.transform);
                    b.transform.SetPositionAndRotation(edgePos, rot);
                }

                if (milestonePrefab != null && i % 40 == 0)
                {
                    var m = (GameObject)PrefabUtility.InstantiatePrefab(milestonePrefab, propsRoot.transform);
                    m.transform.SetPositionAndRotation(s.Position - s.Right * (s.HalfWidth + 0.9f), rot);
                }
            }

            // Narrow Steel Truss Bridge at t=0.48 (dduk2u reference)
            BuildSteelTrussBridge(propsRoot.transform, samples[(int)(samples.Count * 0.48f)]);

            // Hairpin Convex Mirror at t=0.31 (8stu95 reference)
            BuildConvexMirror(propsRoot.transform, samples[(int)(samples.Count * 0.31f)]);

            // Forest Checkpost / Chai Stall at t=0.76 (g94rn5 / szzo1n reference)
            if (cottagePrefab != null)
            {
                var cp = samples[(int)(samples.Count * 0.76f)];
                var hut = (GameObject)PrefabUtility.InstantiatePrefab(cottagePrefab, propsRoot.transform);
                hut.transform.SetPositionAndRotation(cp.Position - cp.Right * 8.5f, Quaternion.LookRotation(cp.Right, Vector3.up));
            }

            // Prayer flags at shallow crossing (t=0.64) & summit (t=0.96)
            if (prayerPrefab != null)
            {
                foreach (float pt in new[] { 0.64f, 0.96f })
                {
                    var sp = samples[Mathf.Clamp((int)(samples.Count * pt), 0, samples.Count - 1)];
                    var pf = (GameObject)PrefabUtility.InstantiatePrefab(prayerPrefab, propsRoot.transform);
                    pf.transform.SetPositionAndRotation(sp.Position, Quaternion.LookRotation(sp.Forward, Vector3.up));
                }
            }
        }

        private static void BuildSteelTrussBridge(Transform parent, RoadSample center)
        {
            var bridge = new GameObject("NarrowSteelTrussBridge");
            bridge.transform.SetParent(parent, false);
            bridge.transform.SetPositionAndRotation(center.Position, Quaternion.LookRotation(center.Forward, Vector3.up));

            Material steelMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_CrashBarrier.mat");
            Material yellowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_MilestoneTop.mat");

            float len = 46f;
            float halfW = 4.2f;
            float h = 5.0f;

            // Side girders + overhead crossbeams
            for (int side = -1; side <= 1; side += 2)
            {
                for (int b = 0; b <= 4; b++)
                {
                    float z = Mathf.Lerp(-len * 0.5f, len * 0.5f, b / 4f);
                    var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    post.transform.SetParent(bridge.transform, false);
                    post.transform.localPosition = new Vector3(side * halfW, h * 0.5f, z);
                    post.transform.localScale = new Vector3(0.35f, h, 0.35f);
                    post.GetComponent<MeshRenderer>().sharedMaterial = (b % 2 == 0) ? yellowMat : steelMat;
                    UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
                }

                var topRail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                topRail.transform.SetParent(bridge.transform, false);
                topRail.transform.localPosition = new Vector3(side * halfW, h, 0f);
                topRail.transform.localScale = new Vector3(0.4f, 0.4f, len);
                topRail.GetComponent<MeshRenderer>().sharedMaterial = steelMat;
                UnityEngine.Object.DestroyImmediate(topRail.GetComponent<Collider>());
            }

            for (int b = 0; b <= 4; b++)
            {
                float z = Mathf.Lerp(-len * 0.5f, len * 0.5f, b / 4f);
                var cross = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cross.transform.SetParent(bridge.transform, false);
                cross.transform.localPosition = new Vector3(0f, h, z);
                cross.transform.localScale = new Vector3(halfW * 2f + 0.4f, 0.3f, 0.3f);
                cross.GetComponent<MeshRenderer>().sharedMaterial = steelMat;
                UnityEngine.Object.DestroyImmediate(cross.GetComponent<Collider>());
            }
        }

        private static void BuildConvexMirror(Transform parent, RoadSample sample)
        {
            var mirror = new GameObject("HairpinConvexMirror");
            mirror.transform.SetParent(parent, false);
            mirror.transform.position = sample.Position + sample.Right * (sample.HalfWidth + 1.0f);
            mirror.transform.rotation = Quaternion.LookRotation(-sample.Forward, Vector3.up);

            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.transform.SetParent(mirror.transform, false);
            post.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            post.transform.localScale = new Vector3(0.1f, 1.3f, 0.1f);
            UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());

            var dish = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dish.transform.SetParent(mirror.transform, false);
            dish.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            dish.transform.localScale = new Vector3(0.9f, 0.9f, 0.25f);
            dish.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_MilestoneTop.mat");
            UnityEngine.Object.DestroyImmediate(dish.GetComponent<Collider>());
        }

        private static void PopulateFoliageAndRocks(Terrain terrain, List<RoadSample> samples)
        {
            var prototypes = new List<TreePrototype>();
            GameObject deodar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/GeneratedMeshes/Trees/DeodarPine_Terrain.prefab");
            GameObject buransh = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/GeneratedMeshes/Trees/BuranshTree_Terrain.prefab");
            GameObject plant = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/GeneratedMeshes/Trees/WildCliffPlant_Card.prefab");
            GameObject rock = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/GeneratedMeshes/Trees/CliffRockOutcrop_Terrain.prefab");

            int dIdx = -1, bIdx = -1, pIdx = -1, rIdx = -1;
            if (deodar != null) { dIdx = prototypes.Count; prototypes.Add(new TreePrototype { prefab = deodar, bendFactor = 0.25f }); }
            if (buransh != null) { bIdx = prototypes.Count; prototypes.Add(new TreePrototype { prefab = buransh, bendFactor = 0.25f }); }
            if (plant != null) { pIdx = prototypes.Count; prototypes.Add(new TreePrototype { prefab = plant, bendFactor = 0.45f }); }
            if (rock != null) { rIdx = prototypes.Count; prototypes.Add(new TreePrototype { prefab = rock, bendFactor = 0f }); }

            TerrainData td = terrain.terrainData;
            td.treePrototypes = prototypes.ToArray();

            var instances = new List<TreeInstance>(3000);
            Vector3 tPos = terrain.transform.position;
            Vector3 tSize = td.size;
            var rng = new System.Random(774411);

            for (int i = 0; i < samples.Count; i += 2)
            {
                var s = samples[i];

                // Wild plants along left cliff edge (-5.5m to -14m)
                if (pIdx >= 0)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        Vector3 wp = s.Position - s.Right * Mathf.Lerp(5.5f, 14f, (float)rng.NextDouble()) + s.Forward * ((float)(rng.NextDouble() - 0.5) * 10f);
                        AddTree(instances, terrain, tPos, tSize, wp, pIdx, Mathf.Lerp(1.0f, 1.7f, (float)rng.NextDouble()), 15f, rng);
                    }
                }

                // 3D Rock outcrops on left cliff (-8m to -18m) & river boulders (+48m to +92m)
                if (rIdx >= 0 && i % 4 == 0)
                {
                    Vector3 cr = s.Position - s.Right * Mathf.Lerp(8f, 18f, (float)rng.NextDouble());
                    AddTree(instances, terrain, tPos, tSize, cr, rIdx, Mathf.Lerp(2.2f, 4.0f, (float)rng.NextDouble()), 15f, rng);

                    Vector3 rb = s.Position + s.Right * Mathf.Lerp(48f, 92f, (float)rng.NextDouble());
                    AddTree(instances, terrain, tPos, tSize, rb, rIdx, Mathf.Lerp(1.6f, 3.2f, (float)rng.NextDouble()), 13.5f, rng);
                }

                // Deodar & Buransh trees on left upper slope (-16m to -48m) & far mountain (+96m to +210m)
                if (dIdx >= 0)
                {
                    Vector3 lt = s.Position - s.Right * Mathf.Lerp(16f, 48f, (float)rng.NextDouble());
                    int lIdx = (bIdx >= 0 && rng.NextDouble() < 0.25) ? bIdx : dIdx;
                    AddTree(instances, terrain, tPos, tSize, lt, lIdx, Mathf.Lerp(1.2f, 1.9f, (float)rng.NextDouble()), 18f, rng);

                    for (int m = 0; m < 2; m++)
                    {
                        Vector3 rt = s.Position + s.Right * Mathf.Lerp(96f, 210f, (float)rng.NextDouble());
                        int rTree = (bIdx >= 0 && rng.NextDouble() < 0.22) ? bIdx : dIdx;
                        AddTree(instances, terrain, tPos, tSize, rt, rTree, Mathf.Lerp(1.6f, 2.8f, (float)rng.NextDouble()), 17.5f, rng);
                    }
                }
            }

            td.SetTreeInstances(instances.ToArray(), true);
            terrain.treeDistance = 420f;
            terrain.treeBillboardDistance = 95f;
            terrain.treeCrossFadeLength = 25f;
            terrain.treeMaximumFullLODCount = 120;
        }

        private static void AddTree(List<TreeInstance> list, Terrain terrain, Vector3 tPos, Vector3 tSize, Vector3 wp, int protoIdx, float scale, float minY, System.Random rng)
        {
            float nx = (wp.x - tPos.x) / tSize.x;
            float nz = (wp.z - tPos.z) / tSize.z;
            if (nx < 0.01f || nx > 0.99f || nz < 0.01f || nz > 0.99f) return;

            float wy = terrain.SampleHeight(wp) + tPos.y;
            if (wy < minY) return;

            list.Add(new TreeInstance
            {
                position = new Vector3(nx, (wy - tPos.y) / tSize.y, nz),
                prototypeIndex = protoIdx,
                widthScale = scale,
                heightScale = scale * Mathf.Lerp(0.95f, 1.25f, (float)rng.NextDouble()),
                rotation = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                color = Color.white,
                lightmapColor = Color.white
            });
        }

        private static void SetupRouteProgressAndLayers(List<Vector3> waypoints)
        {
            var rpmGo = new GameObject("[RouteProgressManager]");
            var rpm = rpmGo.AddComponent<RouteProgressManager>();
            // Start & summit transforms
            var start = new GameObject("RouteStart");
            start.transform.SetParent(rpmGo.transform, false);
            start.transform.position = waypoints[0];
            var end = new GameObject("RouteEnd");
            end.transform.SetParent(rpmGo.transform, false);
            end.transform.position = waypoints[waypoints.Count - 1];
        }

        private static void ConfigureReferenceAtmosphere()
        {
            if (RenderSettings.sun != null)
            {
                RenderSettings.sun.transform.eulerAngles = new Vector3(32f, 128f, 0f);
                RenderSettings.sun.color = new Color(1.0f, 0.93f, 0.82f, 1f);
                RenderSettings.sun.intensity = 1.45f;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.70f, 0.82f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.62f, 0.68f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.28f, 0.24f, 1f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.75f, 0.82f, 0.88f, 1f);
            RenderSettings.fogDensity = 0.00165f;

            var volGo = new GameObject("[GlobalVolume]");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Terrain/HillDriveVolumeProfile.asset");
        }

        private static void EnsureSceneInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
