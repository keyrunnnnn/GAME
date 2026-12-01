using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Splines;

namespace HillDrive.Editor
{
    /// <summary>
    /// Enhances UttarakhandRoute.unity visuals while staying mobile-lightweight:
    /// 1. Upgrades cliff rock & road-cut soil textures and paints soil/rock along the left cut-bank.
    /// 2. Applies HillDrive/HimalayanRiverWater shader to Alaknanda river & stream.
    /// 3. Populates GPU-instanced Terrain Trees: wild plants on left cliff base/ledges,
    ///    Deodar/Buransh trees higher up on the left cliff, and dense pine forest on the far mountain across the river.
    /// </summary>
    public static class UttarakhandVisualEnhancer
    {
        private const string CutSoilTexPath = "Assets/_Project/Textures/Environment/Himalayan_CutSoil.png";
        private const string CliffRockTexPath = "Assets/_Project/Textures/Environment/Himalayan_CliffRock.png";
        private const string AsphaltTexPath = "Assets/_Project/Textures/Environment/BRO_MountainAsphalt.png";
        private const string RiverRapidsTexPath = "Assets/_Project/Textures/Environment/Himalayan_RiverRapids.png";
        private const string ParapetTexPath = "Assets/_Project/Textures/Environment/BRO_ParapetYellowBlack.png";
        private const string SignBoardsTexPath = "Assets/_Project/Textures/Environment/IndianRoadSigns.png";
        private const string WildPlantTexPath = "Assets/_Project/Textures/Environment/WildCliffPlant.png";
        private const string GeneratedTreeDir = "Assets/_Project/GeneratedMeshes/Trees";

        [MenuItem("HillDrive/Environment/Enhance Uttarakhand Visuals")]
        public static void EnhanceUttarakhand()
        {
            ConfigureGeneratedTextures();
            UpgradeRoadAndParapetMaterials();
            UpgradeRiverMaterials();

            Terrain terrain = Object.FindAnyObjectByType<Terrain>();
            SplineContainer spline = Object.FindAnyObjectByType<SplineContainer>();
            if (terrain == null || spline == null)
            {
                Debug.LogError("[HD/Env] Terrain or RoadSpline not found in active scene.");
                return;
            }

            UpgradeTerrainLayersAndPaintCut(terrain, spline);
            PopulateCliffAndMountainFoliage(terrain, spline);
            PlaceBroSignBoards(spline);
            ConfigureAtmosphereAndFog();

            EditorUtility.SetDirty(terrain.terrainData);
            EditorUtility.SetDirty(terrain);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveOpenScenes();

            Debug.Log($"[HD/Env] Uttarakhand visual enhancement complete! Terrain trees={terrain.terrainData.treeInstanceCount}");
        }

        private static void ConfigureGeneratedTextures()
        {
            ConfigureTex(CutSoilTexPath, 512, false, TextureWrapMode.Repeat);
            ConfigureTex(CliffRockTexPath, 512, false, TextureWrapMode.Repeat);
            ConfigureTex(AsphaltTexPath, 512, false, TextureWrapMode.Repeat);
            ConfigureTex(RiverRapidsTexPath, 512, false, TextureWrapMode.Repeat);
            ConfigureTex(ParapetTexPath, 256, false, TextureWrapMode.Repeat);
            ConfigureTex(SignBoardsTexPath, 512, false, TextureWrapMode.Clamp);
            ConfigureTex(WildPlantTexPath, 512, true, TextureWrapMode.Clamp);
            AssetDatabase.Refresh();
        }

        private static void UpgradeRoadAndParapetMaterials()
        {
            Texture2D asphaltTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AsphaltTexPath);
            Texture2D soilTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CutSoilTexPath);

            Material roadMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_NarrowRoadWornAsphalt.mat");
            if (roadMat != null && asphaltTex != null)
            {
                roadMat.SetTexture("_BaseMap", asphaltTex);
                roadMat.SetColor("_BaseColor", new Color(0.88f, 0.88f, 0.88f, 1f));
                roadMat.SetFloat("_Smoothness", 0.18f);
                EditorUtility.SetDirty(roadMat);
            }

            Material shoulderMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SoftShoulder.mat");
            if (shoulderMat != null && soilTex != null)
            {
                shoulderMat.SetTexture("_BaseMap", soilTex);
                shoulderMat.SetColor("_BaseColor", new Color(0.92f, 0.88f, 0.84f, 1f));
                shoulderMat.SetFloat("_Smoothness", 0.08f);
                EditorUtility.SetDirty(shoulderMat);
            }

            Material parapetMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ParapetPillar.mat");
            Texture2D parapetTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParapetTexPath);
            if (parapetMat != null)
            {
                if (parapetTex != null) parapetMat.SetTexture("_BaseMap", parapetTex);
                parapetMat.SetColor("_BaseColor", Color.white);
                parapetMat.SetFloat("_Smoothness", 0.14f);
                EditorUtility.SetDirty(parapetMat);
            }

            Material barrierMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_CrashBarrier.mat");
            if (barrierMat != null)
            {
                barrierMat.SetColor("_BaseColor", new Color(0.76f, 0.78f, 0.80f, 1f));
                barrierMat.SetFloat("_Metallic", 0.65f);
                barrierMat.SetFloat("_Smoothness", 0.52f);
                EditorUtility.SetDirty(barrierMat);
            }

            Material milestoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Milestone.mat");
            if (milestoneMat != null)
            {
                milestoneMat.SetColor("_BaseColor", new Color(0.92f, 0.92f, 0.90f, 1f));
                EditorUtility.SetDirty(milestoneMat);
            }

            Material milestoneTopMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_MilestoneTop.mat");
            if (milestoneTopMat != null)
            {
                milestoneTopMat.SetColor("_BaseColor", new Color(0.95f, 0.78f, 0.12f, 1f));
                EditorUtility.SetDirty(milestoneTopMat);
            }
        }

        private static void ConfigureTex(string path, int maxSize, bool alphaIsTransparency, TextureWrapMode wrap)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter ti) return;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaIsTransparency = alphaIsTransparency;
            ti.wrapMode = wrap;
            ti.mipmapEnabled = true;

            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = maxSize;
            android.format = TextureImporterFormat.ASTC_6x6;
            ti.SetPlatformTextureSettings(android);
            ti.SaveAndReimport();
        }

        private static void UpgradeRiverMaterials()
        {
            Shader waterShader = Shader.Find("HillDrive/HimalayanRiverWater");
            if (waterShader == null)
            {
                Debug.LogWarning("[HD/Env] Shader 'HillDrive/HimalayanRiverWater' not found.");
                return;
            }

            Texture2D rapidsTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RiverRapidsTexPath);

            string[] matGuids = AssetDatabase.FindAssets("Mat_NainiLakeWater t:Material");
            foreach (string g in matGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (mat == null) continue;
                mat.shader = waterShader;
                if (rapidsTex != null) mat.SetTexture("_WaterMap", rapidsTex);
                mat.SetColor("_ShallowColor", new Color(0.24f, 0.72f, 0.75f, 0.90f));
                mat.SetColor("_DeepColor", new Color(0.08f, 0.38f, 0.44f, 0.96f));
                mat.SetVector("_FlowSpeed", new Vector4(0.05f, 0.24f, 0f, 0f));
                mat.SetFloat("_RippleScale", 0.045f);
                mat.SetFloat("_FoamIntensity", 0.65f);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
            }

            string[] streamGuids = AssetDatabase.FindAssets("Mat_AnimatedRiverStream t:Material");
            foreach (string g in streamGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (mat == null) continue;
                mat.shader = waterShader;
                if (rapidsTex != null) mat.SetTexture("_WaterMap", rapidsTex);
                mat.SetColor("_ShallowColor", new Color(0.24f, 0.62f, 0.64f, 0.85f));
                mat.SetColor("_DeepColor", new Color(0.10f, 0.36f, 0.40f, 0.92f));
                mat.SetVector("_FlowSpeed", new Vector4(0.0f, 0.65f, 0f, 0f));
                mat.SetFloat("_RippleScale", 0.14f);
                mat.SetFloat("_FoamIntensity", 0.85f);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
            }
        }

        private static void UpgradeTerrainLayersAndPaintCut(Terrain terrain, SplineContainer spline)
        {
            TerrainData td = terrain.terrainData;
            Texture2D cliffRockTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CliffRockTexPath);
            Texture2D cutSoilTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CutSoilTexPath);

            TerrainLayer[] layers = td.terrainLayers;
            if (layers.Length >= 3)
            {
                if (layers[1] != null && cliffRockTex != null)
                {
                    layers[1].diffuseTexture = cliffRockTex;
                    layers[1].normalMapTexture = null; // Avoid blue-tinted stretched normal mismatch
                    layers[1].tileSize = new Vector2(18f, 18f);
                    EditorUtility.SetDirty(layers[1]);
                }
                if (layers[2] != null && cutSoilTex != null)
                {
                    layers[2].diffuseTexture = cutSoilTex;
                    layers[2].normalMapTexture = null;
                    layers[2].tileSize = new Vector2(12f, 12f);
                    layers[2].diffuseRemapMax = new Color(0.92f, 0.72f, 0.58f, 1f); // Warm Himalayan reddish-brown earth
                    EditorUtility.SetDirty(layers[2]);
                }
            }

            // Paint soil (Layer 2) along road-cut shoulder & cliff base, and rock (Layer 1) on steep cut face
            int alphaW = td.alphamapWidth;
            int alphaH = td.alphamapHeight;
            int numLayers = td.alphamapLayers;
            if (numLayers < 3) return;

            float[,,] alpha = td.GetAlphamaps(0, 0, alphaW, alphaH);
            Vector3 tPos = terrain.transform.position;
            Vector3 tSize = td.size;

            int samples = 420;
            for (int i = 0; i <= samples; i++)
            {
                float t = (float)i / samples;
                SplineUtility.Evaluate(spline.Spline, t, out var lPos, out var lTan, out _);
                Vector3 wPos = spline.transform.TransformPoint((Vector3)lPos);
                Vector3 fwd = spline.transform.TransformDirection((Vector3)lTan);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f) continue;
                fwd.Normalize();
                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x); // +right is valley/river side, -right is left cliff side

                // Multi-biome terrain painting along the route
                if (t < 0.35f)
                {
                    // Zone 1: River gorge & warm terracotta cliff cut
                    PaintRadialBand(alpha, alphaW, alphaH, numLayers, tPos, tSize, wPos - right * 11.5f, 9.5f, 2, 0.90f);
                    PaintRadialBand(alpha, alphaW, alphaH, numLayers, tPos, tSize, wPos + right * 5.8f, 2.8f, 2, 0.80f);
                    PaintRadialBand(alpha, alphaW, alphaH, numLayers, tPos, tSize, wPos - right * 26.0f, 8.5f, 1, 0.85f);
                }
                else if (t < 0.75f)
                {
                    // Zone 2: Lush forest & green terraced valley
                    PaintRadialBand(alpha, alphaW, alphaH, numLayers, tPos, tSize, wPos - right * 6.0f, 3.2f, 2, 0.80f);
                    PaintRadialBand(alpha, alphaW, alphaH, numLayers, tPos, tSize, wPos + right * 5.8f, 2.8f, 2, 0.75f);
                    PaintRadialBand(alpha, alphaW, alphaH, numLayers, tPos, tSize, wPos - right * 17.0f, 11.0f, 0, 0.85f);
                    PaintRadialBand(alpha, alphaW, alphaH, numLayers, tPos, tSize, wPos + right * 20.0f, 14.0f, 0, 0.80f);
                }
                else
                {
                    // Zone 3: High-altitude rocky & snowy summit ridges
                    PaintRadialBand(alpha, alphaW, alphaH, numLayers, tPos, tSize, wPos - right * 7.0f, 4.0f, 2, 0.75f);
                    PaintRadialBand(alpha, alphaW, alphaH, numLayers, tPos, tSize, wPos - right * 18.0f, 9.0f, 1, 0.85f);
                    if (numLayers >= 4 && wPos.y > 190f)
                        PaintRadialBand(alpha, alphaW, alphaH, numLayers, tPos, tSize, wPos - right * 32.0f, 12.0f, 3, 0.80f);
                }
            }

            td.SetAlphamaps(0, 0, alpha);
        }

        private static void PaintRadialBand(
            float[,,] alpha,
            int alphaW,
            int alphaH,
            int numLayers,
            Vector3 tPos,
            Vector3 tSize,
            Vector3 worldCenter,
            float radiusMeters,
            int targetLayer,
            float strength)
        {
            float nx = (worldCenter.x - tPos.x) / tSize.x;
            float nz = (worldCenter.z - tPos.z) / tSize.z;
            int cx = Mathf.RoundToInt(nx * (alphaW - 1));
            int cz = Mathf.RoundToInt(nz * (alphaH - 1));
            int rx = Mathf.CeilToInt((radiusMeters / tSize.x) * alphaW);
            int rz = Mathf.CeilToInt((radiusMeters / tSize.z) * alphaH);
            int r = Mathf.Max(rx, rz);

            for (int dz = -r; dz <= r; dz++)
            {
                int z = cz + dz;
                if (z < 0 || z >= alphaH) continue;
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = cx + dx;
                    if (x < 0 || x >= alphaW) continue;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz) / Mathf.Max(1f, r);
                    if (dist > 1f) continue;

                    float w = (1f - dist) * strength;
                    float oldTarget = alpha[z, x, targetLayer];
                    float newTarget = Mathf.Max(oldTarget, w);
                    float remain = 1f - newTarget;
                    float otherSum = 0f;
                    for (int l = 0; l < numLayers; l++)
                        if (l != targetLayer) otherSum += alpha[z, x, l];

                    for (int l = 0; l < numLayers; l++)
                    {
                        if (l == targetLayer) alpha[z, x, l] = newTarget;
                        else alpha[z, x, l] = otherSum > 0.0001f ? alpha[z, x, l] * (remain / otherSum) : 0f;
                    }
                }
            }
        }

        private static void PopulateCliffAndMountainFoliage(Terrain terrain, SplineContainer spline)
        {
            EnsureFolderExists(GeneratedTreeDir);

            GameObject deodarProto = BuildTerrainTreePrefab("Assets/_Project/Prefabs/Environment/DeodarPine.prefab", "DeodarPine_Terrain");
            GameObject buranshProto = BuildTerrainTreePrefab("Assets/_Project/Prefabs/Environment/BuranshTree.prefab", "BuranshTree_Terrain");
            GameObject plantProto = BuildWildPlantCardPrefab("WildCliffPlant_Card");
            GameObject rockProto = BuildTerrainTreePrefab("Assets/_Project/Prefabs/Environment/Rock_Boulder_Large.prefab", "CliffRockOutcrop_Terrain");

            var prototypes = new List<TreePrototype>();
            int deodarIdx = -1, buranshIdx = -1, plantIdx = -1, rockIdx = -1;
            if (deodarProto != null) { deodarIdx = prototypes.Count; prototypes.Add(new TreePrototype { prefab = deodarProto, bendFactor = 0.25f }); }
            if (buranshProto != null) { buranshIdx = prototypes.Count; prototypes.Add(new TreePrototype { prefab = buranshProto, bendFactor = 0.25f }); }
            if (plantProto != null) { plantIdx = prototypes.Count; prototypes.Add(new TreePrototype { prefab = plantProto, bendFactor = 0.45f }); }
            if (rockProto != null) { rockIdx = prototypes.Count; prototypes.Add(new TreePrototype { prefab = rockProto, bendFactor = 0f }); }

            TerrainData td = terrain.terrainData;
            td.treePrototypes = prototypes.ToArray();

            var instances = new List<TreeInstance>(2500);
            Vector3 tPos = terrain.transform.position;
            Vector3 tSize = td.size;
            var rng = new System.Random(20261201);

            int samples = 360;
            for (int i = 0; i <= samples; i++)
            {
                float t = (float)i / samples;
                SplineUtility.Evaluate(spline.Spline, t, out var lPos, out var lTan, out _);
                Vector3 wPos = spline.transform.TransformPoint((Vector3)lPos);
                Vector3 fwd = spline.transform.TransformDirection((Vector3)lTan);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f) continue;
                fwd.Normalize();
                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

                // 1. Wild plants on left cliff base & lower ledges (-4.8m to -9.5m — right in camera view)
                if (plantIdx >= 0)
                {
                    for (int p = 0; p < 3; p++)
                    {
                        float off = -Mathf.Lerp(4.8f, 9.5f, (float)rng.NextDouble());
                        float along = (float)(rng.NextDouble() - 0.5) * 14f;
                        Vector3 wp = wPos + right * off + fwd * along;
                        TryAddTree(instances, terrain, tPos, tSize, wp, plantIdx,
                            scaleW: Mathf.Lerp(1.1f, 1.9f, (float)rng.NextDouble()),
                            scaleH: Mathf.Lerp(1.0f, 1.8f, (float)rng.NextDouble()),
                            minWorldY: 16f, rng: rng);
                    }
                }

                // 2. Trees higher up on the left cliff (-9.5m to -24m — denser in lush forest zone 0.35..0.75)
                if (deodarIdx >= 0)
                {
                    int leftTreeCount = (t >= 0.35f && t <= 0.75f) ? 3 : 1;
                    for (int lt = 0; lt < leftTreeCount; lt++)
                    {
                        float off = -Mathf.Lerp(9.0f, 24.0f, (float)rng.NextDouble());
                        float along = (float)(rng.NextDouble() - 0.5) * 16f;
                        Vector3 wp = wPos + right * off + fwd * along;
                        int idx = (buranshIdx >= 0 && rng.NextDouble() < 0.30) ? buranshIdx : deodarIdx;
                        float s = Mathf.Lerp(1.1f, 1.85f, (float)rng.NextDouble());
                        TryAddTree(instances, terrain, tPos, tSize, wp, idx, s, s * Mathf.Lerp(0.95f, 1.25f, (float)rng.NextDouble()), 18f, rng);
                    }
                }

                // 3. Far mountain / valley across the right side
                if (deodarIdx >= 0)
                {
                    int rightTreeCount = (t >= 0.35f && t <= 0.75f) ? 5 : 4;
                    float minOff = (t >= 0.35f && t <= 0.75f) ? 14f : 36f;
                    for (int m = 0; m < rightTreeCount; m++)
                    {
                        float off = Mathf.Lerp(minOff, 72f, (float)rng.NextDouble());
                        float along = (float)(rng.NextDouble() - 0.5) * 22f;
                        Vector3 wp = wPos + right * off + fwd * along;
                        int idx = (buranshIdx >= 0 && rng.NextDouble() < 0.25) ? buranshIdx : deodarIdx;
                        float s = Mathf.Lerp(1.6f, 2.8f, (float)rng.NextDouble());
                        TryAddTree(instances, terrain, tPos, tSize, wp, idx, s, s * Mathf.Lerp(1.0f, 1.35f, (float)rng.NextDouble()), 17.5f, rng);
                    }
                }

                // 4. Jagged 3D rock outcrops on left cliff (-6.5m to -14m) & boulders in river (+28m to +46m)
                if (rockIdx >= 0 && i % 2 == 0)
                {
                    float cliffOff = -Mathf.Lerp(6.5f, 14.0f, (float)rng.NextDouble());
                    Vector3 cliffWp = wPos + right * cliffOff + fwd * ((float)(rng.NextDouble() - 0.5) * 14f);
                    TryAddTree(instances, terrain, tPos, tSize, cliffWp, rockIdx,
                        scaleW: Mathf.Lerp(2.4f, 4.4f, (float)rng.NextDouble()),
                        scaleH: Mathf.Lerp(1.6f, 3.0f, (float)rng.NextDouble()),
                        minWorldY: 18f, rng: rng);

                    float rivOff = Mathf.Lerp(28f, 46f, (float)rng.NextDouble());
                    Vector3 rivWp = wPos + right * rivOff + fwd * ((float)(rng.NextDouble() - 0.5) * 18f);
                    TryAddTree(instances, terrain, tPos, tSize, rivWp, rockIdx,
                        scaleW: Mathf.Lerp(1.4f, 2.8f, (float)rng.NextDouble()),
                        scaleH: Mathf.Lerp(0.9f, 1.8f, (float)rng.NextDouble()),
                        minWorldY: 14.5f, rng: rng);
                }
            }

            td.SetTreeInstances(instances.ToArray(), true);

            // Mobile-friendly GPU-instanced tree distances
            terrain.treeDistance = 420f;
            terrain.treeBillboardDistance = 95f;
            terrain.treeCrossFadeLength = 25f;
            terrain.treeMaximumFullLODCount = 120;
        }

        private static void TryAddTree(
            List<TreeInstance> list,
            Terrain terrain,
            Vector3 tPos,
            Vector3 tSize,
            Vector3 worldPos,
            int protoIdx,
            float scaleW,
            float scaleH,
            float minWorldY,
            System.Random rng)
        {
            float nx = (worldPos.x - tPos.x) / tSize.x;
            float nz = (worldPos.z - tPos.z) / tSize.z;
            if (nx < 0.01f || nx > 0.99f || nz < 0.01f || nz > 0.99f) return;

            float wy = terrain.SampleHeight(worldPos) + tPos.y;
            if (wy < minWorldY) return;

            float ny = (wy - tPos.y) / tSize.y;
            list.Add(new TreeInstance
            {
                position = new Vector3(nx, ny, nz),
                prototypeIndex = protoIdx,
                widthScale = scaleW,
                heightScale = scaleH,
                rotation = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                color = Color.white,
                lightmapColor = Color.white
            });
        }

        private static GameObject BuildTerrainTreePrefab(string sourcePrefabPath, string outName)
        {
            string outPrefabPath = $"{GeneratedTreeDir}/{outName}.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(outPrefabPath);
            if (existing != null) return existing;

            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePrefabPath);
            if (src == null) return null;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            try
            {
                var mfs = inst.GetComponentsInChildren<MeshFilter>(true);
                var combines = new List<CombineInstance>();
                var mats = new List<Material>();

                foreach (var mf in mfs)
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mf.sharedMesh == null || mr == null || mr.sharedMaterial == null) continue;
                    // Combine each submesh
                    for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                    {
                        Material m = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : mr.sharedMaterial;
                        if (m == null) continue;
                        m.enableInstancing = true;
                        EditorUtility.SetDirty(m);
                        mats.Add(m);
                        combines.Add(new CombineInstance
                        {
                            mesh = mf.sharedMesh,
                            subMeshIndex = s,
                            transform = inst.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix
                        });
                    }
                }

                Mesh merged = new Mesh { name = $"{outName}_Mesh" };
                merged.CombineMeshes(combines.ToArray(), false, true, false);
                merged.RecalculateBounds();
                merged.UploadMeshData(true);
                AssetDatabase.CreateAsset(merged, $"{GeneratedTreeDir}/{outName}_Mesh.asset");

                GameObject root = new GameObject(outName);
                root.AddComponent<MeshFilter>().sharedMesh = merged;
                var outMr = root.AddComponent<MeshRenderer>();
                outMr.sharedMaterials = mats.ToArray();
                outMr.shadowCastingMode = ShadowCastingMode.On;

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, outPrefabPath);
                Object.DestroyImmediate(root);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        private static GameObject BuildWildPlantCardPrefab(string outName)
        {
            string outPrefabPath = $"{GeneratedTreeDir}/{outName}.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(outPrefabPath);
            if (existing != null) return existing;

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(WildPlantTexPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = new Material(urpLit) { name = "Mat_WildCliffPlant" };
            mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.35f);
            mat.SetFloat("_Cull", 0f); // Double-sided
            mat.SetFloat("_Smoothness", 0.15f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, $"{GeneratedTreeDir}/Mat_WildCliffPlant.mat");

            // Lightweight 2-crossed-quad mesh (8 verts, 4 tris)
            Mesh mesh = new Mesh { name = $"{outName}_Mesh" };
            float w = 1.15f;
            float h = 1.45f;
            mesh.vertices = new[]
            {
                new Vector3(-w, 0f, 0f), new Vector3(w, 0f, 0f), new Vector3(w, h, 0f), new Vector3(-w, h, 0f),
                new Vector3(0f, 0f, -w), new Vector3(0f, 0f, w), new Vector3(0f, h, w), new Vector3(0f, h, -w)
            };
            mesh.uv = new[]
            {
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            AssetDatabase.CreateAsset(mesh, $"{GeneratedTreeDir}/{outName}_Mesh.asset");

            GameObject root = new GameObject(outName);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, outPrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        public static void PlaceBroSignBoards(SplineContainer spline)
        {
            GameObject existing = GameObject.Find("_BRO_SignBoards");
            if (existing != null) Object.DestroyImmediate(existing);

            // Remove old DEV BHOOMI / NH-58 / NH-07 / ELEV landmark boards & archways
            GameObject landmarks = GameObject.Find("Uttarakhand_Landmarks");
            if (landmarks != null) Object.DestroyImmediate(landmarks);
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t != null && (t.name.Contains("RoadArchway") || t.name.Contains("LandmarkSign")))
                    Object.DestroyImmediate(t.gameObject);
            }

            Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(SignBoardsTexPath);
            if (atlas == null) return;

            EnsureFolderExists(GeneratedTreeDir);
            string matPath = $"{GeneratedTreeDir}/Mat_BROSignBoard.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Mat_BROSignBoard" };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", atlas);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.15f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);

            string postMatPath = $"{GeneratedTreeDir}/Mat_BROSignPost.mat";
            Material postMat = AssetDatabase.LoadAssetAtPath<Material>(postMatPath);
            if (postMat == null)
            {
                postMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Mat_BROSignPost" };
                AssetDatabase.CreateAsset(postMat, postMatPath);
            }
            postMat.SetColor("_BaseColor", new Color(0.55f, 0.57f, 0.60f, 1f));
            postMat.SetFloat("_Metallic", 0.4f);
            postMat.enableInstancing = true;
            EditorUtility.SetDirty(postMat);

            // Build 4 quadrant meshes (one per Indian IRC sign in 2x2 atlas)
            Mesh[] signMeshes = new Mesh[4];
            for (int q = 0; q < 4; q++)
            {
                string mPath = $"{GeneratedTreeDir}/IRC_SignQuad_{q}.asset";
                Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(mPath);
                if (m == null)
                {
                    m = new Mesh { name = $"IRC_SignQuad_{q}" };
                    float u0 = (q % 2) * 0.5f;
                    float v1 = 1.0f - (q / 2) * 0.5f;
                    float u1 = u0 + 0.5f;
                    float v0 = v1 - 0.5f;
                    m.vertices = new[]
                    {
                        new Vector3(-0.55f, 1.35f, 0f), new Vector3(0.55f, 1.35f, 0f),
                        new Vector3(0.55f, 2.45f, 0f), new Vector3(-0.55f, 2.45f, 0f)
                    };
                    m.uv = new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) };
                    m.triangles = new[] { 0, 2, 1, 0, 3, 2, 1, 2, 0, 2, 3, 0 };
                    m.RecalculateNormals();
                    m.RecalculateBounds();
                    AssetDatabase.CreateAsset(m, mPath);
                }
                signMeshes[q] = m;
            }

            var root = new GameObject("_BRO_SignBoards");
            int signCount = 22;
            for (int i = 0; i < signCount; i++)
            {
                float t = Mathf.Lerp(0.02f, 0.94f, (float)i / (signCount - 1));
                SplineUtility.Evaluate(spline.Spline, t, out var lPos, out var lTan, out _);
                Vector3 wPos = spline.transform.TransformPoint((Vector3)lPos);
                Vector3 fwd = spline.transform.TransformDirection((Vector3)lTan);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f) continue;
                fwd.Normalize();
                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

                Vector3 signPos = wPos - right * 4.25f;
                var signGo = new GameObject($"IndianRoadSign_{i}");
                signGo.transform.SetParent(root.transform, false);
                signGo.transform.position = signPos;
                signGo.transform.rotation = Quaternion.LookRotation(-fwd, Vector3.up);

                var board = new GameObject("Board");
                board.transform.SetParent(signGo.transform, false);
                board.AddComponent<MeshFilter>().sharedMesh = signMeshes[i % 4];
                var bmr = board.AddComponent<MeshRenderer>();
                bmr.sharedMaterial = mat;
                bmr.shadowCastingMode = ShadowCastingMode.Off;

                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.name = "Pole";
                Object.DestroyImmediate(post.GetComponent<Collider>());
                post.transform.SetParent(signGo.transform, false);
                post.transform.localPosition = new Vector3(0f, 0.95f, 0.02f);
                post.transform.localScale = new Vector3(0.08f, 0.95f, 0.08f);
                var pmr = post.GetComponent<MeshRenderer>();
                pmr.sharedMaterial = postMat;
                pmr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void ConfigureAtmosphereAndFog()
        {
            // Reference Look-Dev (5bgbsg5bgbsg5bgb): Warm morning Himalayan sun + soft cool shadows + pale valley mist
            if (RenderSettings.sun != null)
            {
                RenderSettings.sun.transform.eulerAngles = new Vector3(34f, 128f, 0f);
                RenderSettings.sun.color = new Color(1.0f, 0.93f, 0.82f, 1f);
                RenderSettings.sun.intensity = 1.45f;
                EditorUtility.SetDirty(RenderSettings.sun);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.70f, 0.82f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.62f, 0.68f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.28f, 0.24f, 1f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.75f, 0.82f, 0.88f, 1f);
            RenderSettings.fogDensity = 0.00175f;

            VolumeProfile vol = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Terrain/HillDriveVolumeProfile.asset");
            if (vol != null)
            {
                if (!vol.TryGet<Tonemapping>(out var tone))
                {
                    tone = vol.Add<Tonemapping>(true);
                }
                tone.mode.Override(TonemappingMode.ACES);

                if (!vol.TryGet<ColorAdjustments>(out var ca))
                {
                    ca = vol.Add<ColorAdjustments>(true);
                }
                ca.contrast.Override(16f);
                ca.saturation.Override(15f);
                ca.postExposure.Override(0.15f);
                EditorUtility.SetDirty(vol);
            }
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
