#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using HillDrive.Gameplay;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace HillDrive.Environment
{
    /// <summary>
    /// Phase 6: River Crossing, Causeway, Boulders, and Broken Road Builder.
    /// Creates:
    /// 1. Riverbed terrain depression & causeway crossing with broken edges at Valley 2 (Knot 58-59).
    /// 2. Mobile-friendly animated flowing water plane with flow vector, foam, and WaterCrossingVolume trigger.
    /// 3. Low-poly convex boulders (small for 4L suspension crawling, medium/large for high-centering).
    /// 4. Three authentic Himalayan broken road patches:
    ///    - Collapsed outer cliff edge at Knot 15 (~1650m)
    ///    - Landslide rock debris corridor at Knot 36 (~2850m)
    ///    - Deep rutted mud section at Knot 52 (~4400m)
    /// </summary>
    public static class RiverCrossingBuilder
    {
        public const string WaterMatPath = "Assets/_Project/Materials/Mat_AnimatedRiverStream.mat";
        public const string SmallBoulderPrefab = "Assets/_Project/Prefabs/Environment/Rock_Boulder_Small.prefab";
        public const string MediumBoulderPrefab = "Assets/_Project/Prefabs/Environment/Rock_Boulder_Medium.prefab";
        public const string LargeBoulderPrefab = "Assets/_Project/Prefabs/Environment/Rock_Boulder_Large.prefab";
        public const string WaterSplashPrefab = "Assets/_Project/Prefabs/Environment/WaterSplashParticles.prefab";

        public const string AudioSplashPath = "Assets/_Project/Audio/Water_Splash.wav";
        public const string AudioWadingPath = "Assets/_Project/Audio/Water_Wading_Loop.wav";
        public const string AudioStallPath = "Assets/_Project/Audio/Engine_Water_Stall.wav";

        [MenuItem("HillDrive/Phase 6 River Crossing & Broken Road")]
        public static void BuildPhase6Features()
        {
            var terrain = Terrain.activeTerrain;
            var container = Object.FindAnyObjectByType<SplineContainer>();
            if (container == null || terrain == null)
            {
                Debug.LogError("[HillDrive] SplineContainer or Terrain missing in active scene!");
                return;
            }

            var config = Object.FindAnyObjectByType<UttarakhandRouteConfig>();

            var roadRoot = GameObject.Find("MountainRoadRoot") ?? new GameObject("MountainRoadRoot");

            // 1. Build River Crossing & Causeway at Valley 2 (Knot 58-59)
            BuildValley2RiverCrossing(roadRoot.transform, terrain, container.Spline, config);

            // 2. Build Riverbed Wash at Valley 1 Canyon (Knot 27)
            BuildValley1RiverbedWash(roadRoot.transform, terrain, container.Spline);

            // 3. Build 3 Broken Road Patches
            BuildBrokenRoadPatches(roadRoot.transform, terrain, container.Spline);

            EditorUtility.SetDirty(terrain.terrainData);
            AssetDatabase.SaveAssets();
            Debug.Log("[HillDrive] Successfully built Phase 6 River Crossing, Causeway, Boulders, and Broken Road Patches!");
        }

        public static void BuildValley2RiverCrossing(Transform parent, Terrain terrain, Spline spline, UttarakhandRouteConfig config)
        {
            // Clean up existing river crossing objects if present
            var existing = GameObject.Find("RiverCrossing_WaterfallGorge");
            if (existing != null) Object.DestroyImmediate(existing);

            var oldHazard = GameObject.Find("Hazard_Waterfall_StreamCrossing");
            if (oldHazard != null) Object.DestroyImmediate(oldHazard);

            var root = new GameObject("RiverCrossing_WaterfallGorge");
            root.transform.SetParent(parent, false);

            // Knot 59 low point stream crossing geometry (Valley 2 trough at 225m)
            Vector3 center = (Vector3)spline[59].Position;
            Vector3 pPrev = (Vector3)spline[58].Position;
            Vector3 pNext = (Vector3)spline[60].Position;
            Vector3 roadFwd = new Vector3(pNext.x - pPrev.x, 0f, pNext.z - pPrev.z).normalized;
            Vector3 roadRight = Vector3.Cross(Vector3.up, roadFwd).normalized;

            // River flows from mountain cut (+roadRight) down across the road to valley khai (-roadRight)
            Vector3 flowDir = -roadRight;
            float waterY = 225.28f;

            // 1. Carve Riverbed Depression in Terrain
            CarveRiverbedInTerrain(terrain, center, roadFwd, roadRight, waterY);

            // 2. Create Concrete Causeway Platform with Broken Downstream Edges
            BuildCausewayMesh(root.transform, center, roadFwd, roadRight, waterY);

            // 3. Create Mobile Animated Water Plane
            BuildWaterPlane(root.transform, center, roadFwd, roadRight, flowDir, waterY);

            // 4. Create WaterCrossingVolume Trigger & Audio
            BuildWaterCrossingVolume(root, center, roadFwd, flowDir, waterY, config);

            // 5. Scatter Riverbed Boulders (Small, Medium, Large)
            ScatterRiverBoulders(root.transform, center, roadFwd, roadRight, waterY);
        }

        private static void CarveRiverbedInTerrain(Terrain terrain, Vector3 center, Vector3 roadFwd, Vector3 roadRight, float waterY)
        {
            var td = terrain.terrainData;
            int hRes = td.heightmapResolution;
            Vector3 tSize = td.size;

            float cellX = tSize.x / (hRes - 1);
            float cellZ = tSize.z / (hRes - 1);

            int cx = Mathf.RoundToInt(center.x / cellX);
            int cz = Mathf.RoundToInt(center.z / cellZ);
            int radiusCells = Mathf.CeilToInt(28f / Mathf.Min(cellX, cellZ));

            int x0 = Mathf.Clamp(cx - radiusCells, 0, hRes - 1);
            int x1 = Mathf.Clamp(cx + radiusCells, 0, hRes - 1);
            int z0 = Mathf.Clamp(cz - radiusCells, 0, hRes - 1);
            int z1 = Mathf.Clamp(cz + radiusCells, 0, hRes - 1);

            int width = x1 - x0 + 1;
            int height = z1 - z0 + 1;
            float[,] patch = td.GetHeights(x0, z0, width, height);

            for (int z = 0; z < height; z++)
            {
                float wz = (z0 + z) * cellZ;
                for (int x = 0; x < width; x++)
                {
                    float wx = (x0 + x) * cellX;
                    Vector3 worldPos = new Vector3(wx, 0f, wz);
                    Vector3 delta = worldPos - new Vector3(center.x, 0f, center.z);

                    // Longitudinal distance along road vs lateral distance across road
                    float alongRoad = Vector3.Dot(delta, roadFwd);
                    float acrossRoad = Vector3.Dot(delta, roadRight);

                    // River channel is 14m wide along road, 9.5m across road (within road corridor)
                    if (Mathf.Abs(alongRoad) <= 14f && Mathf.Abs(acrossRoad) <= 9.5f)
                    {
                        float alongT = Mathf.SmoothStep(1f, 0f, Mathf.Abs(alongRoad) / 14f);
                        float acrossT = Mathf.SmoothStep(1f, 0f, Mathf.Abs(acrossRoad) / 9.5f);
                        float falloff = alongT * acrossT;

                        float currentH = patch[z, x] * tSize.y;
                        // Shallow ford line on mountain side (+acrossRoad), deeper pool on valley edge (-acrossRoad)
                        float targetBedH = Mathf.Lerp(waterY - 0.75f, waterY - 0.28f, Mathf.Clamp01((acrossRoad + 4.5f) / 9f));
                        float maxDip = Mathf.Max(currentH - 0.65f, targetBedH);
                        float blendedH = Mathf.Lerp(currentH, maxDip, falloff * 0.85f);
                        patch[z, x] = Mathf.Clamp01(blendedH / tSize.y);
                    }
                }
            }

            td.SetHeights(x0, z0, patch);
        }

        private static void BuildCausewayMesh(Transform parent, Vector3 center, Vector3 roadFwd, Vector3 roadRight, float waterY)
        {
            var causewayGo = new GameObject("Causeway_ConcreteSlab");
            causewayGo.transform.SetParent(parent, false);
            causewayGo.isStatic = true;

            // Causeway slab: 18m long along road, 5.2m wide
            float length = 18f;
            float width = 5.4f;
            Vector3 slabPos = center + Vector3.up * (waterY - 225.0f - 0.22f);

            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = "Causeway_Slab";
            slab.transform.SetParent(causewayGo.transform, false);
            slab.transform.position = center + Vector3.down * 0.125f;
            slab.transform.rotation = Quaternion.LookRotation(roadFwd, Vector3.up);
            slab.transform.localScale = new Vector3(width, 0.25f, length);

            var stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_StoneWall.mat");
            if (stoneMat != null) slab.GetComponent<Renderer>().sharedMaterial = stoneMat;

            // Jagged broken concrete chunks along the downstream edge (flood damage)
            var brokenGroup = new GameObject("Broken_Downstream_Edges");
            brokenGroup.transform.SetParent(causewayGo.transform, false);

            var rng = new System.Random(404);
            for (float d = -length * 0.45f; d <= length * 0.45f; d += 2.2f)
            {
                var chunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chunk.name = $"ConcreteChunk_{d:F0}";
                chunk.transform.SetParent(brokenGroup.transform, false);

                // Positioned on the downstream edge (-roadRight)
                Vector3 edgePos = center - roadRight * (width * 0.5f + 0.35f) + roadFwd * d;
                edgePos.y = waterY - 0.20f + (float)(rng.NextDouble() * 0.25 - 0.12);
                chunk.transform.position = edgePos;

                float rx = (float)(rng.NextDouble() * 28 - 14);
                float ry = (float)(rng.NextDouble() * 60 - 30);
                float rz = (float)(rng.NextDouble() * 25 - 12);
                chunk.transform.rotation = Quaternion.Euler(rx, ry, rz);
                chunk.transform.localScale = new Vector3(0.65f + (float)rng.NextDouble() * 0.4f, 0.40f, 1.2f + (float)rng.NextDouble() * 0.6f);

                if (stoneMat != null) chunk.GetComponent<Renderer>().sharedMaterial = stoneMat;
            }
        }

        private static void BuildWaterPlane(Transform parent, Vector3 center, Vector3 roadFwd, Vector3 roadRight, Vector3 flowDir, float waterY)
        {
            var waterPlaneGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            waterPlaneGo.name = "WaterPlane_AnimatedStream";
            waterPlaneGo.transform.SetParent(parent, false);

            // Plane is 10x10 units by default. Scale: 2.4 along road (24m), 3.2 across road (32m)
            Vector3 planeCenter = center;
            planeCenter.y = waterY;
            waterPlaneGo.transform.position = planeCenter;

            // Orient plane so UV matches flow direction
            Quaternion rot = Quaternion.LookRotation(flowDir, Vector3.up) * Quaternion.Euler(0f, 90f, 0f);
            waterPlaneGo.transform.rotation = rot;
            waterPlaneGo.transform.localScale = new Vector3(2.4f, 1f, 3.2f);

            // Remove default mesh collider (trigger volume handles physics)
            var col = waterPlaneGo.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            var mr = waterPlaneGo.GetComponent<MeshRenderer>();
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
            if (waterMat != null) mr.sharedMaterial = waterMat;

            // Attach RiverWaterFlowAnimator
            var flowAnim = waterPlaneGo.AddComponent<RiverWaterFlowAnimator>();
            flowAnim.ApplyMaterialProperties();
        }

        private static void BuildWaterCrossingVolume(GameObject root, Vector3 center, Vector3 roadFwd, Vector3 flowDir, float waterY, UttarakhandRouteConfig config)
        {
            var trigGo = new GameObject("Trigger_WaterCrossingVolume");
            trigGo.transform.SetParent(root.transform, false);
            trigGo.transform.position = new Vector3(center.x, waterY, center.z);
            trigGo.transform.rotation = Quaternion.LookRotation(roadFwd, Vector3.up);

            var box = trigGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            // Covers 26m along road, 18m across road, 4.5m tall
            box.size = new Vector3(18f, 4.5f, 26f);
            box.center = new Vector3(0f, -0.6f, 0f);

            var volume = trigGo.AddComponent<WaterCrossingVolume>();
            volume.SetWaterSurfaceY(waterY);

            var splashClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioSplashPath);
            var wadeClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioWadingPath);
            var stallClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioStallPath);
            var splashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WaterSplashPrefab);

            volume.SetAudioAndParticles(splashClip, wadeClip, stallClip, splashPrefab);
        }

        private static void ScatterRiverBoulders(Transform parent, Vector3 center, Vector3 roadFwd, Vector3 roadRight, float waterY)
        {
            var boulderGroup = new GameObject("Riverbed_Boulders");
            boulderGroup.transform.SetParent(parent, false);

            var smallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SmallBoulderPrefab);
            var medPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MediumBoulderPrefab);
            var largePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LargeBoulderPrefab);

            var rng = new System.Random(777);

            // 1. Small Boulders on the fordable line (chassis rocks over them in 4L)
            Vector3[] smallOffsets =
            {
                new Vector3(-0.6f, 0f, -4.5f),
                new Vector3(0.8f, 0f, -1.8f),
                new Vector3(-0.4f, 0f, 1.2f),
                new Vector3(0.6f, 0f, 3.8f),
                new Vector3(-1.1f, 0f, 5.5f)
            };

            foreach (var off in smallOffsets)
            {
                if (smallPrefab == null) break;
                Vector3 pos = center + roadRight * off.x + roadFwd * off.z;
                pos.y = waterY - 0.22f; // Barely submerged river rocks
                var b = Object.Instantiate(smallPrefab, boulderGroup.transform);
                b.name = "RiverBoulder_Small";
                b.transform.position = pos;
                b.transform.rotation = Quaternion.Euler((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f);
                float sc = 0.85f + (float)rng.NextDouble() * 0.35f;
                b.transform.localScale = Vector3.one * sc;
            }

            // 2. Medium Boulders flanking the ford path
            Vector3[] medOffsets =
            {
                new Vector3(-2.6f, 0f, -5.2f),
                new Vector3(2.4f, 0f, -2.5f),
                new Vector3(-2.8f, 0f, 2.0f),
                new Vector3(2.6f, 0f, 4.8f),
                new Vector3(-2.4f, 0f, 7.2f)
            };

            foreach (var off in medOffsets)
            {
                if (medPrefab == null) break;
                Vector3 pos = center + roadRight * off.x + roadFwd * off.z;
                pos.y = waterY - 0.35f;
                var b = Object.Instantiate(medPrefab, boulderGroup.transform);
                b.name = "RiverBoulder_Medium";
                b.transform.position = pos;
                b.transform.rotation = Quaternion.Euler((float)rng.NextDouble() * 20f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 20f);
            }

            // 3. Large Boulders in deep water pool & river banks (impassable/high-centering)
            Vector3[] largeOffsets =
            {
                new Vector3(-5.2f, 0f, -4.0f),
                new Vector3(-5.5f, 0f, 3.5f),
                new Vector3(4.8f, 0f, -3.2f),
                new Vector3(5.2f, 0f, 5.0f)
            };

            foreach (var off in largeOffsets)
            {
                if (largePrefab == null) break;
                Vector3 pos = center + roadRight * off.x + roadFwd * off.z;
                pos.y = waterY - 0.55f;
                var b = Object.Instantiate(largePrefab, boulderGroup.transform);
                b.name = "RiverBoulder_Large_HighCenterHazard";
                b.transform.position = pos;
                b.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            }
        }

        public static void BuildValley1RiverbedWash(Transform parent, Terrain terrain, Spline spline)
        {
            var existing = GameObject.Find("RiverbedWash_Valley1");
            if (existing != null) Object.DestroyImmediate(existing);

            var root = new GameObject("RiverbedWash_Valley1");
            root.transform.SetParent(parent, false);

            // Knot 27 Alaknanda Canyon floor (~115m elevation)
            Vector3 p27 = (Vector3)spline[27].Position;
            Vector3 p28 = (Vector3)spline[28].Position;
            Vector3 center = (p27 + p28) * 0.5f;
            Vector3 roadFwd = (p28 - p27).normalized;
            Vector3 roadRight = Vector3.Cross(Vector3.up, roadFwd).normalized;

            var smallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SmallBoulderPrefab);
            var medPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MediumBoulderPrefab);

            var rng = new System.Random(555);
            for (int i = 0; i < 7; i++)
            {
                if (smallPrefab == null) break;
                float lateral = (float)(rng.NextDouble() * 5.0 - 2.5);
                float fwd = (float)(rng.NextDouble() * 22.0 - 11.0);
                Vector3 pos = center + roadRight * lateral + roadFwd * fwd;
                if (terrain != null) pos.y = terrain.SampleHeight(pos) + 0.12f;

                var b = Object.Instantiate((i % 3 == 0 && medPrefab != null) ? medPrefab : smallPrefab, root.transform);
                b.name = $"Valley1_Stone_{i}";
                b.transform.position = pos;
                b.transform.rotation = Quaternion.Euler((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f);
            }
        }

        public static void BuildBrokenRoadPatches(Transform parent, Terrain terrain, Spline spline)
        {
            var existing = GameObject.Find("Uttarakhand_BrokenRoadSections");
            if (existing != null) Object.DestroyImmediate(existing);

            var root = new GameObject("Uttarakhand_BrokenRoadSections");
            root.transform.SetParent(parent, false);

            var rockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_HimalayanRock.mat");
            var stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_StoneWall.mat");
            var mudMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_MudSlide.mat");
            var barrierMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_CrashBarrier.mat");
            var smallRockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SmallBoulderPrefab);
            var medRockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MediumBoulderPrefab);

            // =========================================================================
            // PATCH 1: Collapsed Outer Road Edge (~1650m, Knot 15)
            // =========================================================================
            Vector3 p15 = (Vector3)spline[15].Position;
            Vector3 p16 = (Vector3)spline[16].Position;
            Vector3 c1 = (p15 + p16) * 0.5f;
            Vector3 fwd1 = (p16 - p15).normalized;
            Vector3 right1 = Vector3.Cross(Vector3.up, fwd1).normalized;

            var patch1Go = new GameObject("BrokenPatch1_CollapsedCliffEdge");
            patch1Go.transform.SetParent(root.transform, false);
            patch1Go.transform.position = c1;

            // Fracture outer road edge (-right1 into khai)
            var rng1 = new System.Random(1515);
            for (float z = -8f; z <= 8f; z += 1.8f)
            {
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = $"CollapsedAsphaltChunk_{z:F0}";
                block.transform.SetParent(patch1Go.transform, false);

                Vector3 chunkPos = c1 - right1 * (2.1f + (float)rng1.NextDouble() * 0.8f) + fwd1 * z;
                chunkPos.y -= (0.45f + (float)rng1.NextDouble() * 0.8f);
                block.transform.position = chunkPos;
                block.transform.rotation = Quaternion.Euler((float)rng1.NextDouble() * 35f, (float)rng1.NextDouble() * 45f, (float)rng1.NextDouble() * 30f);
                block.transform.localScale = new Vector3(0.85f, 0.45f, 1.4f);
                if (rockMat != null) block.GetComponent<Renderer>().sharedMaterial = rockMat;
            }

            // Broken barrier post dangling off the cliff
            var brokenPost = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            brokenPost.name = "DanglingBarrierPost";
            brokenPost.transform.SetParent(patch1Go.transform, false);
            brokenPost.transform.position = c1 - right1 * 2.4f + Vector3.down * 0.35f;
            brokenPost.transform.rotation = Quaternion.Euler(42f, 18f, -25f);
            brokenPost.transform.localScale = new Vector3(0.12f, 0.65f, 0.12f);
            if (barrierMat != null) brokenPost.GetComponent<Renderer>().sharedMaterial = barrierMat;

            // Danger warning sign
            var warnSign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            warnSign.name = "HazardWarningSign_CollapsedEdge";
            warnSign.transform.SetParent(patch1Go.transform, false);
            warnSign.transform.position = c1 + right1 * 2.2f + Vector3.up * 1.2f;
            warnSign.transform.rotation = Quaternion.LookRotation(fwd1, Vector3.up);
            warnSign.transform.localScale = new Vector3(0.9f, 0.75f, 0.08f);
            var warnMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ChevronSign.mat");
            if (warnMat != null) warnSign.GetComponent<Renderer>().sharedMaterial = warnMat;

            // =========================================================================
            // PATCH 2: Landslide Rock Debris Corridor (~2850m, Knot 36, Teen Dhara)
            // =========================================================================
            Vector3 p36 = (Vector3)spline[36].Position;
            Vector3 p37 = (Vector3)spline[37].Position;
            Vector3 c2 = (p36 + p37) * 0.5f;
            Vector3 fwd2 = (p37 - p36).normalized;
            Vector3 right2 = Vector3.Cross(Vector3.up, fwd2).normalized;

            var patch2Go = new GameObject("BrokenPatch2_LandslideRockDebris");
            patch2Go.transform.SetParent(root.transform, false);
            patch2Go.transform.position = c2;

            // Dirt/debris mound across the road
            var mound = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mound.name = "LandslideMound_Visual";
            mound.transform.SetParent(patch2Go.transform, false);
            mound.transform.position = c2 + Vector3.up * 0.18f;
            mound.transform.rotation = Quaternion.LookRotation(fwd2, Vector3.up);
            mound.transform.localScale = new Vector3(6.2f, 0.36f, 18.0f);
            if (mudMat != null) mound.GetComponent<Renderer>().sharedMaterial = mudMat;

            // Scattered rocks and boulders across the debris
            var rng2 = new System.Random(3636);
            for (int i = 0; i < 9; i++)
            {
                var prefab = (i % 3 == 0 && medRockPrefab != null) ? medRockPrefab : smallRockPrefab;
                if (prefab == null) continue;

                float x = (float)(rng2.NextDouble() * 3.8 - 1.9);
                float z = (float)(rng2.NextDouble() * 14.0 - 7.0);
                Vector3 rockPos = c2 + right2 * x + fwd2 * z;
                rockPos.y = c2.y + 0.12f;

                var r = Object.Instantiate(prefab, patch2Go.transform);
                r.name = $"DebrisRock_{i}";
                r.transform.position = rockPos;
                r.transform.rotation = Quaternion.Euler((float)rng2.NextDouble() * 360f, (float)rng2.NextDouble() * 360f, (float)rng2.NextDouble() * 360f);
            }

            // Add RoadHazardZone trigger (Mud/Gravel low grip)
            var hzBox2 = patch2Go.AddComponent<BoxCollider>();
            hzBox2.isTrigger = true;
            hzBox2.size = new Vector3(8f, 3.5f, 22f);
            hzBox2.center = new Vector3(0f, 1f, 0f);
            var hz2 = patch2Go.AddComponent<RoadHazardZone>();
            var hzSo2 = new SerializedObject(hz2);
            hzSo2.FindProperty("hazardType").enumValueIndex = (int)RoadHazardType.MudSlide;
            hzSo2.FindProperty("gripMultiplier").floatValue = 0.52f;
            hzSo2.ApplyModifiedPropertiesWithoutUndo();

            // =========================================================================
            // PATCH 3: Rutted Mud Section (~4400m, Knot 52, Ridge 2 Descent)
            // =========================================================================
            Vector3 p52 = (Vector3)spline[52].Position;
            Vector3 p53 = (Vector3)spline[53].Position;
            Vector3 c3 = (p52 + p53) * 0.5f;
            Vector3 fwd3 = (p53 - p52).normalized;
            Vector3 right3 = Vector3.Cross(Vector3.up, fwd3).normalized;

            var patch3Go = new GameObject("BrokenPatch3_RuttedMudSection");
            patch3Go.transform.SetParent(root.transform, false);
            patch3Go.transform.position = c3;

            // Deep mud bed decal
            var mudBed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mudBed.name = "RuttedMudBed_Visual";
            mudBed.transform.SetParent(patch3Go.transform, false);
            mudBed.transform.position = c3 + Vector3.up * 0.08f;
            mudBed.transform.rotation = Quaternion.LookRotation(fwd3, Vector3.up);
            mudBed.transform.localScale = new Vector3(6.5f, 0.12f, 24.0f);
            if (mudMat != null) mudBed.GetComponent<Renderer>().sharedMaterial = mudMat;

            // Tire rut ridges (left and right tire tracks pressed into the mud)
            for (int side = -1; side <= 1; side += 2)
            {
                var rutRidge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rutRidge.name = side < 0 ? "MudRut_LeftRidge" : "MudRut_RightRidge";
                rutRidge.transform.SetParent(patch3Go.transform, false);
                rutRidge.transform.position = c3 + right3 * (side * 1.35f) + Vector3.up * 0.14f;
                rutRidge.transform.rotation = Quaternion.LookRotation(fwd3, Vector3.up);
                rutRidge.transform.localScale = new Vector3(0.55f, 0.14f, 22.0f);
                if (mudMat != null) rutRidge.GetComponent<Renderer>().sharedMaterial = mudMat;
            }

            // Hazard Zone trigger with low grip (0.38) requiring 4WD/4L with Diff-Lock
            var hzBox3 = patch3Go.AddComponent<BoxCollider>();
            hzBox3.isTrigger = true;
            hzBox3.size = new Vector3(7.5f, 3.5f, 26f);
            hzBox3.center = new Vector3(0f, 1f, 0f);
            var hz3 = patch3Go.AddComponent<RoadHazardZone>();
            var hzSo3 = new SerializedObject(hz3);
            hzSo3.FindProperty("hazardType").enumValueIndex = (int)RoadHazardType.MudSlide;
            hzSo3.FindProperty("gripMultiplier").floatValue = 0.38f;
            hzSo3.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
