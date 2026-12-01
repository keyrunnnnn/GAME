using System;
using System.Collections.Generic;
using System.IO;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace HillDrive.Editor
{
    /// <summary>
    /// Generates a 3.8-4.5 km winding Himalayan mountain road using Unity Splines,
    /// carves/flattens the terrain under the road, builds a UV-mapped road mesh + collider,
    /// places valley-side crash barriers and hill-side stone retaining walls/rocks,
    /// and scatters LOD Deodar pine trees and grass away from the road corridor.
    /// </summary>
    public static class MountainRoadGenerator
    {
        public const float RoadWidth = 8.5f;
        public const float HalfRoadWidth = RoadWidth * 0.5f;
        public const float FlatShoulderHalfWidth = 6.0f;
        public const float BlendOuterHalfWidth = 30.0f;
        public const float ValleyBlendOuterHalfWidth = 62.0f;
        public const string RoadMeshPath = "Assets/_Project/Terrain/MountainRoadMesh.asset";
        public const string RoadMaterialPath = "Assets/_Project/Materials/Mat_MountainRoad.mat";

        [MenuItem("HillDrive/3. Generate Winding Mountain Road & Foliage")]
        public static void GenerateRoadAndFoliage()
        {
            Terrain terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            if (terrain == null)
            {
                terrain = HimalayanTerrainGenerator.GenerateTerrainAndAtmosphere();
            }

            List<Vector3> waypoints = BuildHimalayanRouteWaypoints(terrain.terrainData);
            BuildRoadFromWaypoints(terrain, waypoints, RoadMeshPath, RoadMaterialPath, 1400);
        }

        /// <summary>
        /// Reusable spline road + terrain carving + prop placement + mesh batching pipeline
        /// shared across procedural and real-world DEM/GPS maps.
        /// </summary>
        public static void BuildRoadFromWaypoints(
            Terrain terrain,
            List<Vector3> waypoints,
            string roadMeshAssetPath,
            string roadMaterialAssetPath,
            int treeCount = 1400)
        {
            TerrainData td = terrain.terrainData;

            GameObject oldRoad = GameObject.Find("MountainRoadRoot");
            if (oldRoad != null) UnityEngine.Object.DestroyImmediate(oldRoad);

            var roadRoot = new GameObject("MountainRoadRoot");
            var splineGo = new GameObject("RoadSpline");
            splineGo.transform.SetParent(roadRoot.transform, false);
            var splineContainer = splineGo.AddComponent<SplineContainer>();
            Spline spline = splineContainer.Spline;
            spline.Closed = false;

            for (int i = 0; i < waypoints.Count; i++)
            {
                spline.Add(new BezierKnot((float3)waypoints[i]), TangentMode.AutoSmooth);
            }

            float totalLength = spline.GetLength();
            Debug.Log($"[HillDrive] Generated mountain spline length: {totalLength:F0} meters ({totalLength / 1000f:F2} km)");

            int sampleCount = Mathf.Max(400, Mathf.CeilToInt(totalLength / 2.0f));
            var samples = SampleSpline(spline, sampleCount);

            CarveTerrainAlongRoad(td, samples);
            HimalayanTerrainGenerator.PaintSplatmap(td);
            PaintRoadShoulders(td, samples);

            BuildRoadMeshObject(roadRoot.transform, samples, roadMeshAssetPath, roadMaterialAssetPath);
            PlaceRoadsideProps(roadRoot.transform, td, spline, totalLength);

            BatchStaticChildren(roadRoot.transform.Find("CrashBarriers"), "BatchedBarriers", 250f);
            BatchStaticChildren(roadRoot.transform.Find("StoneRetainingWalls"), "BatchedWalls", 250f);

            ScatterTreesAndGrass(td, samples, treeCount);
            PlaceFuelAndHazards(roadRoot.transform, spline, totalLength);

            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();
            Debug.Log("[HillDrive] Road mesh, terrain carving, barriers, retaining walls, and Deodar forest complete.");
        }

        /// <summary>
        /// Returns the start position and forward rotation for spawning the car at the bottom of the hill climb.
        /// </summary>
        public static bool TryGetStartPose(out Vector3 position, out Quaternion rotation)
        {
            var container = UnityEngine.Object.FindAnyObjectByType<SplineContainer>();
            if (container != null && container.Spline != null && container.Spline.Count >= 2)
            {
                float t = Mathf.Min(0.01f, 18f / Mathf.Max(1f, container.Spline.GetLength()));
                float3 pos = container.Spline.EvaluatePosition(t);
                float3 tan = math.normalize(container.Spline.EvaluateTangent(t));
                position = (Vector3)pos + Vector3.up * 0.65f;
                rotation = Quaternion.LookRotation(new Vector3(tan.x, 0f, tan.z).normalized, Vector3.up);
                return true;
            }
            position = new Vector3(280f, 150f, 300f);
            rotation = Quaternion.identity;
            return false;
        }

        private static List<Vector3> BuildHimalayanRouteWaypoints(TerrainData td)
        {
            // Winding Uttarakhand/Himachal hill climb with 6 sweeping hairpin switchbacks (~4.0 km total)
            Vector2[] plan2D =
            {
                new Vector2(260f, 320f),   // Start in lower foothill valley
                new Vector2(460f, 360f),
                new Vector2(690f, 430f),
                new Vector2(880f, 520f),   // Approach Hairpin 1
                new Vector2(930f, 595f),   // Hairpin 1 apex (right -> left climb)
                new Vector2(855f, 650f),
                new Vector2(640f, 700f),
                new Vector2(440f, 770f),   // Approach Hairpin 2
                new Vector2(395f, 845f),   // Hairpin 2 apex
                new Vector2(465f, 905f),
                new Vector2(700f, 955f),
                new Vector2(960f, 1020f),
                new Vector2(1130f, 1090f), // Approach Hairpin 3
                new Vector2(1175f, 1165f), // Hairpin 3 apex
                new Vector2(1095f, 1225f),
                new Vector2(860f, 1265f),
                new Vector2(675f, 1320f),  // Approach Hairpin 4
                new Vector2(630f, 1395f),  // Hairpin 4 apex
                new Vector2(705f, 1455f),
                new Vector2(960f, 1485f),
                new Vector2(1240f, 1515f), // Approach Hairpin 5
                new Vector2(1305f, 1580f), // Hairpin 5 apex
                new Vector2(1235f, 1645f),
                new Vector2(1060f, 1690f), // Approach Hairpin 6
                new Vector2(1030f, 1755f), // Hairpin 6 apex
                new Vector2(1125f, 1800f),
                new Vector2(1390f, 1775f),
                new Vector2(1660f, 1710f)  // Upper ridge lookout finish
            };

            // Compute cumulative 2D distance for steady climb profile
            float[] cumDist = new float[plan2D.Length];
            for (int i = 1; i < plan2D.Length; i++)
            {
                cumDist[i] = cumDist[i - 1] + Vector2.Distance(plan2D[i - 1], plan2D[i]);
            }
            float total2D = Mathf.Max(1f, cumDist[plan2D.Length - 1]);

            // Sample underlying terrain heights and follow hillside contour closely so valley stays open
            var result = new List<Vector3>(plan2D.Length);
            float startTerrainY = td.GetInterpolatedHeight(plan2D[0].x / td.size.x, plan2D[0].y / td.size.z);
            float endTerrainY = td.GetInterpolatedHeight(plan2D[plan2D.Length - 1].x / td.size.x, plan2D[plan2D.Length - 1].y / td.size.z);
            float startY = startTerrainY;
            float endY = Mathf.Max(startY + 140f, endTerrainY);

            for (int i = 0; i < plan2D.Length; i++)
            {
                float progress = cumDist[i] / total2D;
                float targetClimb = Mathf.Lerp(startY, endY, progress);
                float terrainY = td.GetInterpolatedHeight(plan2D[i].x / td.size.x, plan2D[i].y / td.size.z);
                float y = Mathf.Lerp(targetClimb, terrainY, 0.72f);
                result.Add(new Vector3(plan2D[i].x, y, plan2D[i].y));
            }

            // Guarantee gentle road grade (max ~10% between adjacent knots)
            for (int pass = 0; pass < 4; pass++)
            {
                for (int i = 1; i < result.Count; i++)
                {
                    float dist = Vector2.Distance(new Vector2(result[i - 1].x, result[i - 1].z), new Vector2(result[i].x, result[i].z));
                    float maxDelta = dist * 0.105f;
                    float dy = result[i].y - result[i - 1].y;
                    if (Mathf.Abs(dy) > maxDelta)
                    {
                        Vector3 p = result[i];
                        p.y = result[i - 1].y + Mathf.Sign(dy) * maxDelta;
                        result[i] = p;
                    }
                }
            }

            return result;
        }

        private struct RoadSample
        {
            public Vector3 Position;
            public Vector3 Forward;
            public Vector3 Right;
            public float Distance;
        }

        private static List<RoadSample> SampleSpline(Spline spline, int count)
        {
            var list = new List<RoadSample>(count + 1);
            float accumDist = 0f;
            Vector3 prev = (Vector3)spline.EvaluatePosition(0f);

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

                list.Add(new RoadSample
                {
                    Position = pos,
                    Forward = tan,
                    Right = right,
                    Distance = accumDist
                });
            }
            return list;
        }

        private static void CarveTerrainAlongRoad(TerrainData td, List<RoadSample> samples)
        {
            int hRes = td.heightmapResolution;
            float[,] heights = td.GetHeights(0, 0, hRes, hRes);
            float[,] minDistSq = new float[hRes, hRes];
            float[,] targetRoadY = new float[hRes, hRes];
            float[,] valleySideFactor = new float[hRes, hRes];

            // Precompute valley side (+1 = right, -1 = left) per sample
            float[] sampleValleySign = new float[samples.Count];
            for (int i = 0; i < samples.Count; i++)
            {
                RoadSample s = samples[i];
                float hLeft = SampleWorldHeight(td, s.Position - s.Right * 20f);
                float hRight = SampleWorldHeight(td, s.Position + s.Right * 20f);
                sampleValleySign[i] = hRight <= hLeft ? 1f : -1f;
            }

            float maxSearchDist = ValleyBlendOuterHalfWidth + 4f;
            float maxDistSq = maxSearchDist * maxSearchDist;

            for (int y = 0; y < hRes; y++)
                for (int x = 0; x < hRes; x++)
                    minDistSq[y, x] = float.MaxValue;

            float cellWorldX = td.size.x / (hRes - 1);
            float cellWorldZ = td.size.z / (hRes - 1);
            int padCells = Mathf.CeilToInt(maxSearchDist / Mathf.Min(cellWorldX, cellWorldZ)) + 1;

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
                        if (d2 < maxDistSq && d2 < minDistSq[gz, gx])
                        {
                            minDistSq[gz, gx] = d2;
                            targetRoadY[gz, gx] = s.Position.y;
                            float lateralDot = dx * s.Right.x + dz * s.Right.z;
                            valleySideFactor[gz, gx] = lateralDot * sampleValleySign[i] > 0f ? 1f : 0f;
                        }
                    }
                }
            }

            for (int gz = 0; gz < hRes; gz++)
            {
                for (int gx = 0; gx < hRes; gx++)
                {
                    float d2 = minDistSq[gz, gx];
                    if (d2 >= maxDistSq) continue;

                    float dist = Mathf.Sqrt(d2);
                    float curH = heights[gz, gx] * td.size.y;
                    float desiredH = targetRoadY[gz, gx] - 0.24f; // Keep terrain cleanly below road surface

                    if (dist <= FlatShoulderHalfWidth)
                    {
                        heights[gz, gx] = Mathf.Clamp01(desiredH / td.size.y);
                    }
                    else if (valleySideFactor[gz, gx] > 0.5f)
                    {
                        // Open up a sweeping Himalayan valley vista on the valley side
                        if (dist < ValleyBlendOuterHalfWidth)
                        {
                            float t = Mathf.InverseLerp(FlatShoulderHalfWidth, ValleyBlendOuterHalfWidth, dist);
                            float valleyDrop = desiredH - (dist - FlatShoulderHalfWidth) * 0.42f;
                            float targetValley = Mathf.Min(curH, valleyDrop);
                            float smooth = 1f - Mathf.Pow(t, 2.2f);
                            float blended = Mathf.Lerp(curH, targetValley, smooth);
                            heights[gz, gx] = Mathf.Clamp01(blended / td.size.y);
                        }
                    }
                    else if (dist < BlendOuterHalfWidth)
                    {
                        float t = Mathf.InverseLerp(FlatShoulderHalfWidth, BlendOuterHalfWidth, dist);
                        float smooth = t * t * (3f - 2f * t);
                        float blended = Mathf.Lerp(desiredH, curH, smooth);
                        heights[gz, gx] = Mathf.Clamp01(blended / td.size.y);
                    }
                }
            }

            td.SetHeights(0, 0, heights);
        }

        private static void PaintRoadShoulders(TerrainData td, List<RoadSample> samples)
        {
            int aRes = td.alphamapResolution;
            int layers = td.terrainLayers.Length;
            if (layers < 2) return;

            float[,,] splat = td.GetAlphamaps(0, 0, aRes, aRes);
            float cellX = td.size.x / aRes;
            float cellZ = td.size.z / aRes;
            float outer = HalfRoadWidth + 5.5f;
            float outerSq = outer * outer;
            int pad = Mathf.CeilToInt(outer / Mathf.Min(cellX, cellZ)) + 1;

            foreach (var s in samples)
            {
                int cx = Mathf.RoundToInt(s.Position.x / cellX);
                int cz = Mathf.RoundToInt(s.Position.z / cellZ);
                int x0 = Mathf.Max(0, cx - pad);
                int x1 = Mathf.Min(aRes - 1, cx + pad);
                int z0 = Mathf.Max(0, cz - pad);
                int z1 = Mathf.Min(aRes - 1, cz + pad);

                for (int gz = z0; gz <= z1; gz++)
                {
                    float wz = (gz + 0.5f) * cellZ;
                    float dz = wz - s.Position.z;
                    for (int gx = x0; gx <= x1; gx++)
                    {
                        float wx = (gx + 0.5f) * cellX;
                        float dx = wx - s.Position.x;
                        float d2 = dx * dx + dz * dz;
                        if (d2 > outerSq) continue;

                        float d = Mathf.Sqrt(d2);
                        float soilWeight = 1f - Mathf.InverseLerp(HalfRoadWidth, outer, d);
                        if (soilWeight <= 0.01f) continue;

                        // Layer 1 = Soil
                        for (int l = 0; l < layers; l++)
                        {
                            splat[gz, gx, l] *= (1f - soilWeight);
                        }
                        splat[gz, gx, 1] += soilWeight;
                    }
                }
            }

            td.SetAlphamaps(0, 0, splat);
        }

        private static void BuildRoadMeshObject(Transform parent, List<RoadSample> samples, string roadMeshAssetPath, string roadMaterialAssetPath)
        {
            // 4 vertices per cross-section: LeftSkirt, LeftEdge, RightEdge, RightSkirt
            int count = samples.Count;
            var verts = new Vector3[count * 4];
            var uvs = new Vector2[count * 4];
            var tris = new int[(count - 1) * 18];

            for (int i = 0; i < count; i++)
            {
                RoadSample s = samples[i];
                Vector3 left = s.Position - s.Right * HalfRoadWidth;
                Vector3 right = s.Position + s.Right * HalfRoadWidth;
                Vector3 leftSkirt = s.Position - s.Right * (HalfRoadWidth + 0.75f) + Vector3.down * 0.65f;
                Vector3 rightSkirt = s.Position + s.Right * (HalfRoadWidth + 0.75f) + Vector3.down * 0.65f;

                int vi = i * 4;
                verts[vi + 0] = leftSkirt;
                verts[vi + 1] = left;
                verts[vi + 2] = right;
                verts[vi + 3] = rightSkirt;

                float v = s.Distance / 14f;
                uvs[vi + 0] = new Vector2(0.0f, v);
                uvs[vi + 1] = new Vector2(0.02f, v);
                uvs[vi + 2] = new Vector2(0.98f, v);
                uvs[vi + 3] = new Vector2(1.0f, v);
            }

            int ti = 0;
            for (int i = 0; i < count - 1; i++)
            {
                int a = i * 4;
                int b = (i + 1) * 4;

                // 3 quads per segment (left skirt, road surface, right skirt)
                for (int q = 0; q < 3; q++)
                {
                    int a0 = a + q;
                    int a1 = a + q + 1;
                    int b0 = b + q;
                    int b1 = b + q + 1;

                    tris[ti++] = a0;
                    tris[ti++] = b0;
                    tris[ti++] = b1;

                    tris[ti++] = a0;
                    tris[ti++] = b1;
                    tris[ti++] = a1;
                }
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(roadMeshAssetPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "MountainRoadMesh" };
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                AssetDatabase.CreateAsset(mesh, roadMeshAssetPath);
            }
            else
            {
                mesh.Clear();
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material roadMat = ProceduralAssetFactory.GetOrCreateMaterial(
                roadMaterialAssetPath, urpLit, Color.white, 0.14f, true);
            Texture2D roadTex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                Path.Combine(ProceduralAssetFactory.RoadTexDir, "Road_Asphalt.png"));
            if (roadTex != null)
            {
                if (roadMat.HasProperty("_BaseMap")) roadMat.SetTexture("_BaseMap", roadTex);
                else roadMat.mainTexture = roadTex;
            }
            Texture2D roadNorm = ProceduralAssetFactory.EnsureNormalMapImport(
                Path.Combine(ProceduralAssetFactory.RoadTexDir, "Road_Asphalt_Normal.png"));
            if (roadNorm != null && roadMat.HasProperty("_BumpMap"))
            {
                roadMat.SetTexture("_BumpMap", roadNorm);
                roadMat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(roadMat);

            var roadMeshGo = new GameObject("MountainRoadMesh");
            roadMeshGo.transform.SetParent(parent, false);
            roadMeshGo.isStatic = true;
            roadMeshGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            roadMeshGo.AddComponent<MeshRenderer>().sharedMaterial = roadMat;
            var mc = roadMeshGo.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
        }

        private static void PlaceRoadsideProps(Transform parent, TerrainData td, Spline spline, float totalLength)
        {
            var barrierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "CrashBarrier.prefab"));
            var wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "StoneRetainingWall.prefab"));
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
            var wallsGroup = new GameObject("StoneRetainingWalls");
            wallsGroup.transform.SetParent(parent, false);
            var rocksGroup = new GameObject("HillsideRocks");
            rocksGroup.transform.SetParent(parent, false);
            var signsGroup = new GameObject("RoadSignsAndMilestones");
            signsGroup.transform.SetParent(parent, false);

            // Start & Summit Archways
            if (archPrefab != null)
            {
                SpawnAtSplineT(archPrefab, signsGroup.transform, spline, 0.008f);
                SpawnAtSplineT(archPrefab, signsGroup.transform, spline, 0.985f);
            }

            var rng = new System.Random(909);
            float stepDist = 4.2f;
            int steps = Mathf.FloorToInt(totalLength / stepDist);
            float nextMilestoneDist = 1000f;
            int lastSignStep = -20;

            for (int i = 2; i < steps - 2; i++)
            {
                float dist = i * stepDist;
                float t = dist / totalLength;
                Vector3 pos = (Vector3)spline.EvaluatePosition(t);
                Vector3 tan = ((Vector3)spline.EvaluateTangent(t)).normalized;
                Vector3 flatFwd = new Vector3(tan.x, 0f, tan.z).normalized;
                if (flatFwd.sqrMagnitude < 0.001f) continue;
                Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;

                Vector3 leftCheck = pos - right * 11f;
                Vector3 rightCheck = pos + right * 11f;
                float leftTerrainY = SampleWorldHeight(td, leftCheck);
                float rightTerrainY = SampleWorldHeight(td, rightCheck);

                // Hairpin chevron warning signs on outer edge of sharp bends
                if (signPrefab != null && i - lastSignStep > 14 && t < 0.96f)
                {
                    float tAhead = Mathf.Clamp01((dist + 18f) / totalLength);
                    Vector3 tanAhead = ((Vector3)spline.EvaluateTangent(tAhead)).normalized;
                    Vector3 flatAhead = new Vector3(tanAhead.x, 0f, tanAhead.z).normalized;
                    float turnAngle = Vector3.SignedAngle(flatFwd, flatAhead, Vector3.up);
                    if (Mathf.Abs(turnAngle) > 16f)
                    {
                        // Outer side of turn catches driver headlights/eye line
                        Vector3 outerSide = turnAngle > 0f ? -right : right;
                        Vector3 signPos = pos + outerSide * (HalfRoadWidth + 0.6f);
                        Quaternion signRot = Quaternion.LookRotation(-flatFwd, Vector3.up);
                        SpawnProp(signPrefab, signsGroup.transform, signPos, signRot);
                        lastSignStep = i;
                    }
                }

                // Kilometer milestones every 1 km
                if (milestonePrefab != null && dist >= nextMilestoneDist)
                {
                    bool valleyOnRight = rightTerrainY < leftTerrainY;
                    Vector3 side = valleyOnRight ? right : -right;
                    SpawnProp(milestonePrefab, signsGroup.transform, pos + side * (HalfRoadWidth + 0.7f), Quaternion.LookRotation(tan, Vector3.up));
                    nextMilestoneDist += 1000f;
                }

                // Valley-side crash barriers (drop > 1.4m)
                if (barrierPrefab != null)
                {
                    if (pos.y - leftTerrainY > 1.4f)
                        SpawnProp(barrierPrefab, barriersGroup.transform, pos - right * (HalfRoadWidth + 0.15f), Quaternion.LookRotation(tan, Vector3.up));
                    if (pos.y - rightTerrainY > 1.4f)
                        SpawnProp(barrierPrefab, barriersGroup.transform, pos + right * (HalfRoadWidth + 0.15f), Quaternion.LookRotation(tan, Vector3.up));
                }

                // Continuous hill-side stone retaining walls (cut slope rise > 1.8m)
                if (wallPrefab != null)
                {
                    if (leftTerrainY - pos.y > 1.8f)
                        SpawnProp(wallPrefab, wallsGroup.transform, pos - right * (HalfRoadWidth + 0.85f) + Vector3.down * 0.2f, Quaternion.LookRotation(tan, Vector3.up));
                    if (rightTerrainY - pos.y > 1.8f)
                        SpawnProp(wallPrefab, wallsGroup.transform, pos + right * (HalfRoadWidth + 0.85f) + Vector3.down * 0.2f, Quaternion.LookRotation(tan, Vector3.up));
                }

                // 3D cliff boulder clusters along hillside cut slopes to cover stretched terrain triangles
                if (rockPrefab != null && i % 4 == 0)
                {
                    bool leftIsHill = leftTerrainY > rightTerrainY;
                    Vector3 sideDir = leftIsHill ? -right : right;
                    float lateral = HalfRoadWidth + 2.6f + (float)rng.NextDouble() * 3.8f;
                    Vector3 rockPos = pos + sideDir * lateral;
                    rockPos.y = SampleWorldHeight(td, rockPos) - 0.65f;
                    var rGo = SpawnProp(rockPrefab, rocksGroup.transform, rockPos, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                    float rs = 1.2f + (float)rng.NextDouble() * 1.6f;
                    rGo.transform.localScale = new Vector3(rs, rs * 0.85f, rs);

                    // Add secondary companion boulder for natural cliff cluster
                    if (i % 8 == 0)
                    {
                        Vector3 sidePos = rockPos + tan * 2.1f + sideDir * 1.4f;
                        sidePos.y = SampleWorldHeight(td, sidePos) - 0.55f;
                        var r2 = SpawnProp(rockPrefab, rocksGroup.transform, sidePos, Quaternion.Euler(10f, (float)rng.NextDouble() * 360f, 0f));
                        float rs2 = rs * 0.72f;
                        r2.transform.localScale = new Vector3(rs2, rs2 * 0.9f, rs2);
                    }
                }
            }
        }

        private static void SpawnAtSplineT(GameObject prefab, Transform parent, Spline spline, float t)
        {
            Vector3 pos = (Vector3)spline.EvaluatePosition(t);
            Vector3 tan = ((Vector3)spline.EvaluateTangent(t)).normalized;
            Vector3 flatFwd = new Vector3(tan.x, 0f, tan.z).normalized;
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
            SpawnProp(prefab, parent, pos, Quaternion.LookRotation(flatFwd, Vector3.up));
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
                mr.enabled = false; // Disable per-segment renderer while preserving colliders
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

        private static GameObject SpawnProp(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            return go;
        }

        private static void ScatterTreesAndGrass(TerrainData td, List<RoadSample> samples, int targetTrees)
        {
            // Build quick 2D road mask at alphamap resolution (approx 4m per cell)
            int maskRes = 512;
            bool[,] blockedForTrees = new bool[maskRes, maskRes];
            bool[,] blockedForGrass = new bool[maskRes, maskRes];

            float cellX = td.size.x / maskRes;
            float cellZ = td.size.z / maskRes;
            int treePad = Mathf.CeilToInt(12.5f / Mathf.Min(cellX, cellZ));
            int grassPad = Mathf.CeilToInt(7.5f / Mathf.Min(cellX, cellZ));

            foreach (var s in samples)
            {
                int cx = Mathf.RoundToInt(s.Position.x / cellX);
                int cz = Mathf.RoundToInt(s.Position.z / cellZ);

                for (int dz = -treePad; dz <= treePad; dz++)
                {
                    int gz = cz + dz;
                    if (gz < 0 || gz >= maskRes) continue;
                    for (int dx = -treePad; dx <= treePad; dx++)
                    {
                        int gx = cx + dx;
                        if (gx < 0 || gx >= maskRes) continue;
                        if (dx * dx + dz * dz <= treePad * treePad)
                            blockedForTrees[gz, gx] = true;
                        if (dx * dx + dz * dz <= grassPad * grassPad)
                            blockedForGrass[gz, gx] = true;
                    }
                }
            }

            // Scatter Deodar pine trees
            var trees = new List<TreeInstance>(targetTrees);
            var rng = new System.Random(1204);
            int attempts = 0;

            while (trees.Count < targetTrees && attempts < 14000)
            {
                attempts++;
                float nx = Mathf.Lerp(0.04f, 0.96f, (float)rng.NextDouble());
                float nz = Mathf.Lerp(0.04f, 0.96f, (float)rng.NextDouble());

                int mx = Mathf.Clamp((int)(nx * maskRes), 0, maskRes - 1);
                int mz = Mathf.Clamp((int)(nz * maskRes), 0, maskRes - 1);
                if (blockedForTrees[mz, mx]) continue;

                float worldH = td.GetInterpolatedHeight(nx, nz);
                float slope = td.GetSteepness(nx, nz);
                if (worldH < 65f || worldH > 395f || slope > 33f) continue;

                float scale = Mathf.Lerp(0.85f, 1.55f, (float)rng.NextDouble());
                int protoIdx = (td.treePrototypes != null && td.treePrototypes.Length > 1 && rng.NextDouble() < 0.16) ? 1 : 0;
                trees.Add(new TreeInstance
                {
                    prototypeIndex = protoIdx,
                    position = new Vector3(nx, worldH / td.size.y, nz),
                    widthScale = scale,
                    heightScale = scale * Mathf.Lerp(0.92f, 1.18f, (float)rng.NextDouble()),
                    rotation = (float)rng.NextDouble() * Mathf.PI * 2f,
                    color = Color.Lerp(new Color(0.82f, 0.88f, 0.82f), Color.white, (float)rng.NextDouble()),
                    lightmapColor = Color.white
                });
            }

            td.treeInstances = trees.ToArray();

            // Paint mobile-safe grass detail layer
            if (td.detailPrototypes != null && td.detailPrototypes.Length > 0)
            {
                int dRes = td.detailResolution;
                int[,] details = new int[dRes, dRes];
                for (int y = 0; y < dRes; y++)
                {
                    float nz = (float)y / dRes;
                    int mz = Mathf.Clamp((int)(nz * maskRes), 0, maskRes - 1);
                    for (int x = 0; x < dRes; x++)
                    {
                        float nx = (float)x / dRes;
                        int mx = Mathf.Clamp((int)(nx * maskRes), 0, maskRes - 1);
                        if (blockedForGrass[mz, mx]) continue;

                        float worldH = td.GetInterpolatedHeight(nx, nz);
                        float slope = td.GetSteepness(nx, nz);
                        if (worldH > 365f || slope > 29f) continue;

                        float patch = Mathf.PerlinNoise(nx * 24f + 3.1f, nz * 24f + 6.7f);
                        details[y, x] = patch > 0.48f ? (patch > 0.72f ? 3 : 1) : 0;
                    }
                }
                td.SetDetailLayer(0, 0, 0, details);
            }

            Debug.Log($"[HillDrive] Scattered {trees.Count} Deodar pine trees and hillside grass.");
        }

        private static void PlaceFuelAndHazards(Transform parent, Spline spline, float totalLength)
        {
            var fuelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "FuelJerrycan.prefab"));
            var waterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "WaterCrossingHazard.prefab"));
            var mudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "MudSlideHazard.prefab"));

            var group = new GameObject("FuelAndHazards");
            group.transform.SetParent(parent, false);

            if (fuelPrefab != null)
            {
                float[] fuelTs = { 0.28f, 0.56f, 0.82f };
                foreach (float t in fuelTs)
                {
                    SpawnAtSplineT(fuelPrefab, group.transform, spline, t);
                }
            }

            if (waterPrefab != null)
            {
                SpawnAtSplineT(waterPrefab, group.transform, spline, 0.34f);
                SpawnAtSplineT(waterPrefab, group.transform, spline, 0.68f);
            }

            if (mudPrefab != null)
            {
                SpawnAtSplineT(mudPrefab, group.transform, spline, 0.48f);
            }
        }

        private static float SampleWorldHeight(TerrainData td, Vector3 worldPos)
        {
            float nx = Mathf.Clamp01(worldPos.x / td.size.x);
            float nz = Mathf.Clamp01(worldPos.z / td.size.z);
            return td.GetInterpolatedHeight(nx, nz);
        }
    }
}
