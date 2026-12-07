#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HillDrive.Editor
{
    /// <summary>
    /// Comprehensive mobile graphics upgrade across all 5 HillDrive scenes:
    /// 1. Rebuilds HillDriveVolumeProfile with real ACES Tonemapping, Color Grading, Bloom & Vignette.
    /// 2. Creates & assigns custom Triplanar Himalayan Terrain material (zero cliff texture stretching).
    /// 3. Polishes Road, Parapet, Barrier, Rock, Pine Foliage, River Water, Skybox & Vehicle PBR materials.
    /// 4. Enables Post-Processing + FXAA + Sky ReflectionProbes + Crisp Directional Shadows on every scene.
    /// 5. Snaps/cleans floating rocks & foliage above cliffs.
    /// 6. Builds a 3D Golden-Hour Himalayan Showroom Diorama in MainMenu.unity.
    /// </summary>
    public static class GraphicsOverhaulUtility
    {
        private const string VolumeProfilePath = "Assets/_Project/Terrain/HillDriveVolumeProfile.asset";
        private const string TriplanarMatPath = "Assets/_Project/Materials/Mat_HimalayanTriplanarTerrain.mat";

        [MenuItem("HillDrive/Environment/Run Full Graphics Overhaul (All Scenes)")]
        public static void RunFullGraphicsOverhaul()
        {
            VolumeProfile profile = RebuildVolumeProfile();
            Material triplanarMat = BuildTriplanarTerrainMaterial();
            PolishAllMaterials();
            PolishSkyboxes();

            string[] gameplayScenes =
            {
                "Assets/_Project/Scenes/UttarakhandRoute.unity",
                "Assets/_Project/Scenes/DevprayagRoute.unity",
                "Assets/_Project/Scenes/HaldwaniNainital.unity",
                "Assets/_Project/Scenes/HillDrive.unity"
            };

            foreach (string sPath in gameplayScenes)
            {
                UpgradeGameplayScene(sPath, profile, triplanarMat);
            }

            UpgradeMainMenuShowroom(profile);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HD/Graphics] Full Graphics Overhaul complete across all 5 scenes!");
        }

        private static VolumeProfile RebuildVolumeProfile()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath) != null)
            {
                AssetDatabase.DeleteAsset(VolumeProfilePath);
            }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            // 1. ACES Filmic Tonemapping
            var tonemap = ScriptableObject.CreateInstance<Tonemapping>();
            tonemap.name = "Tonemapping";
            tonemap.active = true;
            tonemap.mode.overrideState = true;
            tonemap.mode.value = TonemappingMode.ACES;
            AssetDatabase.AddObjectToAsset(tonemap, profile);
            profile.components.Add(tonemap);

            // 2. Color Adjustments (vibrant alpine sunlight + rich shadow contrast)
            var colorAdj = ScriptableObject.CreateInstance<ColorAdjustments>();
            colorAdj.name = "ColorAdjustments";
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.14f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 14f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 13f;
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(1.02f, 1.00f, 0.97f, 1f);
            AssetDatabase.AddObjectToAsset(colorAdj, profile);
            profile.components.Add(colorAdj);

            // 3. Subtle Mobile Bloom (headlights, brake lights, sun glints on water & car chrome)
            var bloom = ScriptableObject.CreateInstance<Bloom>();
            bloom.name = "Bloom";
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.08f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.26f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.62f;
            AssetDatabase.AddObjectToAsset(bloom, profile);
            profile.components.Add(bloom);

            // 4. Subtle Vignette framing
            var vignette = ScriptableObject.CreateInstance<Vignette>();
            vignette.name = "Vignette";
            vignette.active = true;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.16f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.45f;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.03f, 0.05f, 0.08f, 1f);
            AssetDatabase.AddObjectToAsset(vignette, profile);
            profile.components.Add(vignette);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static Material BuildTriplanarTerrainMaterial()
        {
            Shader shader = Shader.Find("HillDrive/HimalayanTriplanarTerrain");
            if (shader == null)
            {
                Debug.LogError("[HD/Graphics] Shader HillDrive/HimalayanTriplanarTerrain not found!");
                return null;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(TriplanarMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, TriplanarMatPath);
            }
            else
            {
                mat.shader = shader;
            }

            var rockTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Environment/Himalayan_CliffRock.png")
                          ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Terrain/Terrain_Rock.png");
            var rockBump = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Terrain/Terrain_Rock_Normal.png");
            var soilTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Environment/Himalayan_CutSoil.png")
                          ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Terrain/Terrain_Soil.png");
            var grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Terrain/Terrain_Grass.png");
            var snowTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Terrain/Terrain_Snow.png");

            if (rockTex != null) mat.SetTexture("_RockTex", rockTex);
            if (rockBump != null) mat.SetTexture("_RockBump", rockBump);
            if (soilTex != null) mat.SetTexture("_SoilTex", soilTex);
            if (grassTex != null) mat.SetTexture("_GrassTex", grassTex);
            if (snowTex != null) mat.SetTexture("_SnowTex", snowTex);

            mat.SetColor("_RockColor", new Color(0.76f, 0.72f, 0.65f, 1f));
            mat.SetFloat("_RockScale", 0.085f);
            mat.SetFloat("_RockBumpScale", 1.15f);
            mat.SetColor("_SoilColor", new Color(0.74f, 0.66f, 0.54f, 1f));
            mat.SetFloat("_SoilScale", 0.11f);
            mat.SetColor("_GrassColor", new Color(0.42f, 0.56f, 0.28f, 1f));
            mat.SetFloat("_GrassScale", 0.075f);
            mat.SetColor("_SnowColor", new Color(0.93f, 0.96f, 1.0f, 1f));
            mat.SetFloat("_SnowHeight", 285f);
            mat.SetFloat("_SnowBlend", 55f);
            mat.SetFloat("_RockSlopeStart", 0.27f);
            mat.SetFloat("_RockSlopeSharpness", 5.5f);
            mat.SetFloat("_StrataStrength", 0.18f);
            mat.SetFloat("_MacroVariation", 0.22f);
            mat.SetFloat("_Smoothness", 0.06f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void PolishAllMaterials()
        {
            Texture2D asphaltNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Road/Road_Asphalt_Normal.png");
            Texture2D rockTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Environment/Himalayan_CliffRock.png");
            Texture2D rockNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Terrain/Terrain_Rock_Normal.png");
            Texture2D riverTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Environment/Himalayan_RiverRapids.png");

            // 1. Road asphalt normal & specular polish
            string[] roadMats =
            {
                "Assets/_Project/Materials/Mat_NarrowRoadWornAsphalt.mat",
                "Assets/_Project/Materials/Mat_MountainRoad.mat",
                "Assets/_Project/Materials/Mat_NarrowRoadPatched.mat"
            };
            foreach (var p in roadMats)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) continue;
                if (asphaltNorm != null && m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap", asphaltNorm);
                    m.SetFloat("_BumpScale", 0.85f);
                    m.EnableKeyword("_NORMALMAP");
                }
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.24f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.84f, 0.84f, 0.86f, 1f));
                EditorUtility.SetDirty(m);
            }

            // 2. Parapet & Crash Barrier
            SetMatProps("Assets/_Project/Materials/Mat_ParapetPillar.mat", new Color(0.90f, 0.88f, 0.84f, 1f), 0.0f, 0.12f);
            SetMatProps("Assets/_Project/Materials/Mat_CrashBarrier.mat", new Color(0.76f, 0.79f, 0.82f, 1f), 0.72f, 0.56f);

            // 3. Deodar Pine Trees & Foliage (rich Himalayan evergreen, not dark blue-black cones)
            SetMatProps("Assets/_Project/Materials/Mat_DeodarFoliage.mat", new Color(0.18f, 0.36f, 0.17f, 1f), 0.0f, 0.08f);
            SetMatProps("Assets/_Project/Materials/Mat_DeodarTrunk.mat", new Color(0.36f, 0.26f, 0.18f, 1f), 0.0f, 0.06f);
            SetMatProps("Assets/_Project/Materials/Mat_BuranshBlossom.mat", new Color(0.45f, 0.24f, 0.18f, 1f), 0.0f, 0.08f);

            // 4. Himalayan Rocks (Triplanar rock shader with zero vertical stretching!)
            var rockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_HimalayanRock.mat");
            Shader triShader = Shader.Find("HillDrive/HimalayanTriplanarTerrain");
            if (rockMat != null && triShader != null)
            {
                rockMat.shader = triShader;
                if (rockTex != null) rockMat.SetTexture("_RockTex", rockTex);
                if (rockNorm != null) rockMat.SetTexture("_RockBump", rockNorm);
                var soilT = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Environment/Himalayan_CutSoil.png");
                if (soilT != null) rockMat.SetTexture("_SoilTex", soilT);
                if (rockTex != null) rockMat.SetTexture("_GrassTex", rockTex);
                rockMat.SetColor("_RockColor", new Color(0.76f, 0.72f, 0.65f, 1f));
                rockMat.SetColor("_SoilColor", new Color(0.72f, 0.67f, 0.58f, 1f));
                rockMat.SetColor("_GrassColor", new Color(0.68f, 0.65f, 0.58f, 1f));
                rockMat.SetFloat("_RockScale", 0.14f);
                rockMat.SetFloat("_RockBumpScale", 1.15f);
                rockMat.SetFloat("_RockSlopeStart", 0.02f);
                rockMat.SetFloat("_RockSlopeSharpness", 8.0f);
                rockMat.SetFloat("_SnowHeight", 9999f);
                rockMat.SetFloat("_Smoothness", 0.06f);
                EditorUtility.SetDirty(rockMat);
            }

            // 5. River Water Materials
            Shader waterShader = Shader.Find("HillDrive/HimalayanRiverWater");
            string[] waterMats =
            {
                "Assets/_Project/Materials/Mat_AnimatedRiverStream.mat",
                "Assets/_Project/Materials/Mat_WaterStream.mat",
                "Assets/_Project/Materials/Mat_NainiLakeWater.mat"
            };
            foreach (var p in waterMats)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null || waterShader == null) continue;
                m.shader = waterShader;
                if (riverTex != null) m.SetTexture("_WaterMap", riverTex);
                m.SetColor("_ShallowColor", new Color(0.10f, 0.44f, 0.46f, 0.92f));
                m.SetColor("_DeepColor", new Color(0.03f, 0.16f, 0.22f, 0.97f));
                m.SetFloat("_SpecularIntensity", 1.15f);
                EditorUtility.SetDirty(m);
            }

            // 6. Vehicle PBR Polish (clearcoat paint, glossy tinted glass, brushed metallic rims, matte rubber tyres)
            SetMatProps("Assets/_Project/Materials/Mat_TharBody.mat", new Color(0.84f, 0.11f, 0.11f, 1f), 0.14f, 0.84f);
            SetMatProps("Assets/_Project/Materials/Mat_TharGlass.mat", new Color(0.05f, 0.09f, 0.13f, 0.92f), 0.25f, 0.96f);
            SetMatProps("Assets/_Project/Materials/Mat_TharRim.mat", new Color(0.82f, 0.84f, 0.87f, 1f), 0.86f, 0.80f);
            SetMatProps("Assets/_Project/Materials/Mat_TharTire.mat", new Color(0.11f, 0.11f, 0.12f, 1f), 0.0f, 0.14f);
            SetMatProps("Assets/_Project/Materials/Mat_TharTrim.mat", new Color(0.14f, 0.14f, 0.15f, 1f), 0.08f, 0.34f);

            // Also polish tree materials inside GeneratedMeshes/Trees if any
            string[] treeMatGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/GeneratedMeshes/Trees", "Assets/_Project/Materials" });
            foreach (string g in treeMatGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                string lower = p.ToLowerInvariant();
                if (lower.Contains("pine") || lower.Contains("foliage") || lower.Contains("leaf") || lower.Contains("deodar"))
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                    if (m != null && m.HasProperty("_BaseColor"))
                    {
                        Color c = m.GetColor("_BaseColor");
                        // Fix overly dark blue-black silhouettes
                        if (c.g < 0.22f && c.b >= c.g)
                        {
                            m.SetColor("_BaseColor", new Color(0.17f, 0.34f, 0.17f, 1f));
                            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
                            EditorUtility.SetDirty(m);
                        }
                    }
                }
            }
        }

        private static void PolishSkyboxes()
        {
            Shader procSky = Shader.Find("Skybox/Procedural");

            var skyDay = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkyDay.mat");
            if (skyDay != null && procSky != null)
            {
                skyDay.shader = procSky;
                skyDay.SetFloat("_SunDisk", 2f); // High quality sun disk
                skyDay.SetFloat("_SunSize", 0.045f);
                skyDay.SetFloat("_SunSizeConvergence", 6f);
                skyDay.SetFloat("_AtmosphereThickness", 0.95f);
                skyDay.SetColor("_SkyTint", new Color(0.44f, 0.68f, 0.96f, 1f));
                skyDay.SetColor("_GroundColor", new Color(0.46f, 0.52f, 0.58f, 1f));
                skyDay.SetFloat("_Exposure", 1.35f);
                EditorUtility.SetDirty(skyDay);
            }

            var skySunset = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkySunset.mat");
            if (skySunset != null && procSky != null)
            {
                skySunset.shader = procSky;
                skySunset.SetFloat("_SunDisk", 2f);
                skySunset.SetFloat("_SunSize", 0.065f);
                skySunset.SetFloat("_SunSizeConvergence", 5f);
                skySunset.SetFloat("_AtmosphereThickness", 1.45f);
                skySunset.SetColor("_SkyTint", new Color(0.76f, 0.58f, 0.50f, 1f));
                skySunset.SetColor("_GroundColor", new Color(0.34f, 0.32f, 0.36f, 1f));
                skySunset.SetFloat("_Exposure", 1.32f);
                EditorUtility.SetDirty(skySunset);
            }
        }

        private static void UpgradeGameplayScene(string scenePath, VolumeProfile profile, Material triplanarMat)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // 1. Apply Triplanar Terrain Material to all Terrains (eliminates cliff stretching!)
            foreach (var terrain in Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include))
            {
                if (triplanarMat != null)
                {
                    terrain.materialTemplate = triplanarMat;
                    terrain.drawInstanced = false;
                    terrain.treeBillboardDistance = 1200f; // Keep lush 3D green Deodar meshes instead of dark URP billboards!
                    terrain.treeDistance = 420f;
                    terrain.shadowCastingMode = ShadowCastingMode.On;
                    EditorUtility.SetDirty(terrain);
                }

                // Also fix any dark/neon tree prototype materials baked into terrainData
                if (terrain.terrainData != null && terrain.terrainData.treePrototypes != null)
                {
                    foreach (var tp in terrain.terrainData.treePrototypes)
                    {
                        if (tp.prefab == null) continue;
                        foreach (var mr in tp.prefab.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            var mat = mr.sharedMaterial;
                            if (mat == null || !mat.HasProperty("_BaseColor")) continue;
                            Color c = mat.GetColor("_BaseColor");
                            if (c.r > 0.65f && c.g < 0.25f && c.b < 0.25f) // neon red mushroom tree
                            {
                                mat.SetColor("_BaseColor", new Color(0.24f, 0.40f, 0.20f, 1f));
                                EditorUtility.SetDirty(mat);
                            }
                            else if (c.g < 0.22f && c.r < 0.22f && c.b > 0.15f) // black-blue pine silhouette
                            {
                                mat.SetColor("_BaseColor", new Color(0.18f, 0.35f, 0.18f, 1f));
                                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
                                EditorUtility.SetDirty(mat);
                            }
                        }
                    }
                }
            }

            // 2. Enable Post-Processing + FXAA + Shadows on all Cameras
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                var uac = cam.GetComponent<UniversalAdditionalCameraData>();
                if (uac == null) uac = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                uac.renderPostProcessing = true;
                uac.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                uac.renderShadows = true;
                cam.allowHDR = true;
                EditorUtility.SetDirty(cam);
                EditorUtility.SetDirty(uac);
            }

            // 3. Ensure Global Volume with ACES Tonemapping + Bloom + Color Grading
            EnsureGlobalVolume(profile);

            // 4. Ensure Sky ReflectionProbe so metallic cars & windshields reflect the Himalayan sky!
            EnsureSkyReflectionProbe(new Vector3(0f, 200f, 0f), new Vector3(20000f, 5000f, 20000f));

            // 5. Crisp Sunlit Himalayan Daylight & Bright Sky Ambient
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.86f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.84f, 0.87f, 0.90f);
            RenderSettings.ambientGroundColor = new Color(0.46f, 0.43f, 0.38f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.70f, 0.82f, 0.94f);
            RenderSettings.fogDensity = 0.00055f;

            var skyDay = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkyDay.mat");
            if (skyDay != null) RenderSettings.skybox = skyDay;

            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.type != LightType.Directional) continue;
                l.transform.rotation = Quaternion.Euler(50f, -52f, 0f);
                l.color = new Color(1.0f, 0.97f, 0.90f);
                l.intensity = 1.85f;
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.56f;
                l.shadowBias = 0.04f;
                l.shadowNormalBias = 0.35f;
                EditorUtility.SetDirty(l);
                break;
            }

            // 6. Clean up severe floating rocks/overhangs/bushes above terrain on Uttarakhand & Devprayag
            var mainTerrain = Object.FindAnyObjectByType<Terrain>();
            if (mainTerrain != null)
            {
                int snapped = 0, removed = 0;
                var allGoes = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude);
                foreach (var go in allGoes)
                {
                    if (go == null || !go.activeInHierarchy) continue;
                    string n = go.name.ToLowerInvariant();
                    bool isProp = n.Contains("rock") || n.Contains("boulder") || n.Contains("overhang") || n.Contains("bush") || n.Contains("plant") || n.Contains("shrub");
                    if (!isProp || n.Contains("road") || n.Contains("car") || n.Contains("wheel") || n.Contains("sign")) continue;
                    if (go.GetComponent<MeshRenderer>() == null) continue;

                    float terrainY = mainTerrain.SampleHeight(go.transform.position) + mainTerrain.transform.position.y;
                    float floatGap = go.transform.position.y - terrainY;
                    if (floatGap > 10f)
                    {
                        Object.DestroyImmediate(go);
                        removed++;
                    }
                    else if (floatGap > 1.2f)
                    {
                        Vector3 p = go.transform.position;
                        p.y = terrainY - 0.35f;
                        go.transform.position = p;
                        snapped++;
                    }
                }
                if (snapped > 0 || removed > 0)
                    Debug.Log($"[HD/Graphics] {scene.name}: grounded {snapped} floating props, removed {removed} mid-air rocks.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void UpgradeMainMenuShowroom(VolumeProfile profile)
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);

            // Remove old diorama if re-running
            var oldDiorama = GameObject.Find("HimalayanShowroomDiorama");
            if (oldDiorama != null) Object.DestroyImmediate(oldDiorama);

            var dioramaRoot = new GameObject("HimalayanShowroomDiorama");

            // Find turntable position so plinth sits exactly beneath showcased cars
            Vector3 turntablePos = Vector3.zero;
            var blobObj = GameObject.Find("MenuBlobShadow");
            var tt = GameObject.Find("VehicleTurntable") ?? GameObject.Find("Turntable") ?? GameObject.Find("ShowcaseAnchor");
            if (blobObj != null) turntablePos = new Vector3(blobObj.transform.position.x, blobObj.transform.position.y - 0.14f, blobObj.transform.position.z);
            else if (tt != null) turntablePos = tt.transform.position;

            var rockTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Environment/Himalayan_CliffRock.png");
            var rockNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Terrain/Terrain_Rock_Normal.png");
            var asphaltTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Road/Road_Asphalt.png");
            var asphaltNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Road/Road_Asphalt_Normal.png");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            // 1. Clean Dark Stone Showroom Plinth under the car (no yellow road center line!)
            var plinthMat = LoadOrCreateMat("Assets/_Project/Materials/Mat_ShowroomPlinth.mat", urpLit);
            if (asphaltTex != null) plinthMat.SetTexture("_BaseMap", asphaltTex);
            if (asphaltNorm != null) { plinthMat.SetTexture("_BumpMap", asphaltNorm); plinthMat.EnableKeyword("_NORMALMAP"); }
            plinthMat.SetColor("_BaseColor", new Color(0.28f, 0.30f, 0.34f, 1f));
            plinthMat.SetFloat("_Smoothness", 0.38f);
            plinthMat.SetFloat("_Metallic", 0.12f);
            EditorUtility.SetDirty(plinthMat);

            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plinth.name = "ShowroomStonePlinth";
            plinth.transform.SetParent(dioramaRoot.transform, false);
            plinth.transform.position = turntablePos + new Vector3(0f, -0.22f, 0f);
            plinth.transform.localScale = new Vector3(8.2f, 0.22f, 8.2f);
            plinth.GetComponent<MeshRenderer>().sharedMaterial = plinthMat;
            Object.DestroyImmediate(plinth.GetComponent<Collider>());

            // Subtle warm golden LED/stone bevel ring around plinth
            var ringMat = LoadOrCreateMat("Assets/_Project/Materials/Mat_ShowroomRing.mat", urpLit);
            ringMat.SetColor("_BaseColor", new Color(0.95f, 0.68f, 0.26f, 1f));
            ringMat.SetColor("_EmissionColor", new Color(1.1f, 0.68f, 0.22f, 1f));
            ringMat.EnableKeyword("_EMISSION");
            ringMat.SetFloat("_Metallic", 0.6f);
            ringMat.SetFloat("_Smoothness", 0.7f);
            EditorUtility.SetDirty(ringMat);

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "ShowroomAccentRim";
            ring.transform.SetParent(dioramaRoot.transform, false);
            ring.transform.position = turntablePos + new Vector3(0f, -0.25f, 0f);
            ring.transform.localScale = new Vector3(8.55f, 0.16f, 8.55f);
            ring.GetComponent<MeshRenderer>().sharedMaterial = ringMat;
            Object.DestroyImmediate(ring.GetComponent<Collider>());

            // Mountain viewpoint cliff ledge below plinth
            var ridgeMat = LoadOrCreateMat("Assets/_Project/Materials/Mat_ShowroomMountainRidge.mat", urpLit);
            if (rockTex != null) ridgeMat.SetTexture("_BaseMap", rockTex);
            if (rockNorm != null) { ridgeMat.SetTexture("_BumpMap", rockNorm); ridgeMat.EnableKeyword("_NORMALMAP"); }
            ridgeMat.SetColor("_BaseColor", new Color(0.24f, 0.29f, 0.38f, 1f));
            ridgeMat.SetFloat("_Smoothness", 0.08f);
            EditorUtility.SetDirty(ridgeMat);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "ViewpointGround";
            ground.transform.SetParent(dioramaRoot.transform, false);
            ground.transform.position = turntablePos + new Vector3(0f, -0.42f, 0f);
            ground.transform.localScale = new Vector3(12f, 1f, 12f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = plinthMat;
            Object.DestroyImmediate(ground.GetComponent<Collider>());

            // 2. Distant Open-Horizon Himalayan Mountain Silhouettes (leaving crisp sky visible!)
            Vector3[] peakOffsets =
            {
                new Vector3(-75f, -10f, 135f),
                new Vector3(-25f, -12f, 155f),
                new Vector3(32f, -10f, 145f),
                new Vector3(85f, -12f, 125f),
                new Vector3(-110f, -14f, 80f),
                new Vector3(115f, -14f, 70f)
            };
            Vector3[] peakScales =
            {
                new Vector3(58f, 24f, 42f),
                new Vector3(68f, 30f, 45f),
                new Vector3(62f, 26f, 44f),
                new Vector3(54f, 22f, 40f),
                new Vector3(48f, 20f, 38f),
                new Vector3(50f, 21f, 38f)
            };

            for (int i = 0; i < peakOffsets.Length; i++)
            {
                var peak = GameObject.CreatePrimitive(PrimitiveType.Cube);
                peak.name = $"HimalayanPeak_{i + 1}";
                peak.transform.SetParent(dioramaRoot.transform, false);
                peak.transform.position = turntablePos + peakOffsets[i];
                peak.transform.rotation = Quaternion.Euler(24f, 35f + i * 27f, 45f);
                peak.transform.localScale = peakScales[i];
                peak.GetComponent<MeshRenderer>().sharedMaterial = ridgeMat;
                Object.DestroyImmediate(peak.GetComponent<Collider>());
            }

            // 3. Real DeodarPine.prefab Trees Framing the Distant Horizon tastefully
            var pinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/DeodarPine.prefab");
            Vector3[] treeOffsets =
            {
                new Vector3(-24f, -0.42f, 34f),
                new Vector3(-32f, -0.42f, 24f),
                new Vector3(22f, -0.42f, 36f),
                new Vector3(30f, -0.42f, 26f),
                new Vector3(-14f, -0.42f, 48f),
                new Vector3(15f, -0.42f, 46f)
            };
            for (int i = 0; i < treeOffsets.Length; i++)
            {
                if (pinePrefab != null)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pinePrefab);
                    inst.name = $"ShowroomPine_{i + 1}";
                    inst.transform.SetParent(dioramaRoot.transform, false);
                    inst.transform.position = turntablePos + treeOffsets[i];
                    inst.transform.rotation = Quaternion.Euler(0f, i * 63f, 0f);
                    inst.transform.localScale = Vector3.one * (0.70f + (i % 3) * 0.16f);
                }
            }

            // 4. Bright Golden-Morning Himalayan Showroom Lighting (front-3/4 key + alpine fill + rim)
            var skyDayMenu = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkyDay.mat");
            if (skyDayMenu != null) RenderSettings.skybox = skyDayMenu;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.75f, 0.87f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.88f, 0.82f, 0.76f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.36f, 0.34f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.92f);
            RenderSettings.fogDensity = 0.0042f;

            // Key Directional Light shining directly onto front-3/4 of the showcased SUV
            Light keyLight = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.type == LightType.Directional) { keyLight = l; break; }
            }
            if (keyLight == null)
            {
                var lGo = new GameObject("ShowroomKeyLight");
                keyLight = lGo.AddComponent<Light>();
                keyLight.type = LightType.Directional;
            }
            keyLight.transform.rotation = Quaternion.Euler(34f, 32f, 0f);
            keyLight.color = new Color(1.0f, 0.96f, 0.88f);
            keyLight.intensity = 2.0f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 0.55f;
            EditorUtility.SetDirty(keyLight);

            // Warm Rim Light behind the vehicle for crisp SUV silhouette highlights
            var rimGo = new GameObject("ShowroomRimLight");
            rimGo.transform.SetParent(dioramaRoot.transform, false);
            rimGo.transform.rotation = Quaternion.Euler(22f, -145f, 0f);
            var rimLight = rimGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(1.0f, 0.82f, 0.58f);
            rimLight.intensity = 0.95f;
            rimLight.shadows = LightShadows.None;

            // Enable Post-Processing + FXAA + Skybox Clear on MainMenu Camera
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.allowHDR = true;
                var uac = cam.GetComponent<UniversalAdditionalCameraData>();
                if (uac == null) uac = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                uac.renderPostProcessing = true;
                uac.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                uac.renderShadows = true;
                EditorUtility.SetDirty(cam);
                EditorUtility.SetDirty(uac);
            }

            EnsureGlobalVolume(profile);
            EnsureSkyReflectionProbe(turntablePos + Vector3.up * 2f, new Vector3(40f, 20f, 40f));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void CreateStylizedDeodar(Transform parent, string name, Vector3 pos, float scale, Material foliageMat, Material trunkMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * scale;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(root.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            trunk.transform.localScale = new Vector3(0.32f, 1.5f, 0.32f);
            trunk.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;
            Object.DestroyImmediate(trunk.GetComponent<Collider>());

            float[] heights = { 2.4f, 3.6f, 4.7f, 5.6f };
            float[] radii = { 2.3f, 1.85f, 1.35f, 0.80f };
            for (int i = 0; i < heights.Length; i++)
            {
                var tier = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                tier.transform.SetParent(root.transform, false);
                tier.transform.localPosition = new Vector3(0f, heights[i], 0f);
                tier.transform.localScale = new Vector3(radii[i], 1.15f, radii[i]);
                tier.GetComponent<MeshRenderer>().sharedMaterial = foliageMat;
                Object.DestroyImmediate(tier.GetComponent<Collider>());
            }
        }

        private static void EnsureGlobalVolume(VolumeProfile profile)
        {
            if (profile == null) return;
            var vol = Object.FindAnyObjectByType<Volume>();
            if (vol == null)
            {
                var go = new GameObject("GlobalPostProcessVolume");
                vol = go.AddComponent<Volume>();
            }
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(vol);
        }

        private static void EnsureSkyReflectionProbe(Vector3 pos, Vector3 size)
        {
            var probe = Object.FindAnyObjectByType<ReflectionProbe>();
            if (probe == null)
            {
                var go = new GameObject("HimalayanSkyReflectionProbe");
                probe = go.AddComponent<ReflectionProbe>();
            }
            probe.transform.position = pos;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = 0; // Skybox reflection only = ultra-fast mobile performance + clean reflections!
            probe.size = size;
            probe.resolution = 128;
            probe.intensity = 1.05f;
            EditorUtility.SetDirty(probe);
        }

        private static void SetMatProps(string path, Color col, float metallic, float smoothness)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
        }

        private static Material LoadOrCreateMat(string path, Shader shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = shader;
            }
            return m;
        }
    }
}
#endif
