using System.Collections.Generic;
using System.IO;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEngine;

namespace HillDrive.Editor
{
    public static class VehicleCatalogBuilder
    {
        private const string ShowcaseDir = "Assets/Resources/Prefabs/Showcase";
        private const string GameplayDir = "Assets/Resources/Vehicles";
        private const string FortunerMatDir = "Assets/_Project/Materials/Vehicles/Fortuner";
        private const string JimnyMatDir = "Assets/_Project/Materials/Vehicles/Jimny";

        [MenuItem("HillDrive/Catalog/Build 15-Car Showcase and Gameplay Prefabs")]
        public static void BuildAllCatalogPrefabs()
        {
            if (!Directory.Exists(ShowcaseDir)) Directory.CreateDirectory(ShowcaseDir);
            if (!Directory.Exists(GameplayDir)) Directory.CreateDirectory(GameplayDir);
            if (!Directory.Exists(FortunerMatDir)) Directory.CreateDirectory(FortunerMatDir);

            Material boleroMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Vehicles/Mat_BoleroBody.mat");
            var fortunerMats = EnsureFortunerMaterials();

            // 1. BoleroCar (Mahindra Bolero)
            BuildVehicleShowcaseAndGameplay(
                "BoleroCar",
                "Assets/_Project/Models/Vehicles/Bolero/BoleroToolbag.fbx",
                Quaternion.identity,
                boleroMat,
                new Vector3(1.75f, 1.80f, 4.10f),
                new Vector3(0f, 0.90f, 0f),
                1880f, 2750f, 102f, true
            );

            // 2. ScorpioNCar (Mahindra Scorpio N) — Classic Scorpio removed
            BuildVehicleShowcaseAndGameplay(
                "ScorpioNCar",
                "Assets/_Project/Models/Vehicles/ScorpioN/scorpio_n.fbx",
                Quaternion.Euler(0f, 180f, 0f),
                null,
                new Vector3(1.88f, 1.85f, 4.65f),
                new Vector3(0f, 0.92f, 0f),
                1880f, 2800f, 120f, true
            );

            // 3. WranglerCar (Jeep Wrangler Rubicon)
            BuildVehicleShowcaseAndGameplay(
                "WranglerCar",
                "Assets/_Project/Models/Vehicles/Wrangler/FIANL_MODEL.fbx",
                Quaternion.identity,
                null,
                new Vector3(1.85f, 1.85f, 4.30f),
                new Vector3(0f, 0.92f, 0f),
                1820f, 2650f, 116f, true
            );

            // 4. DefenderCar — NO fallback; defender .glb is unimported
            BuildVehicleShowcaseAndGameplay(
                "DefenderCar",
                "Assets/_Project/Models/Vehicles/Defender/defender .glb",
                Quaternion.identity,
                null,
                new Vector3(1.95f, 1.90f, 4.85f),
                new Vector3(0f, 0.95f, 0f),
                2100f, 3100f, 125f, true
            );

            // 5. FortunerCar (Toyota Fortuner 2021) — remap white FBX materials to URP/Lit PBR
            BuildVehicleShowcaseAndGameplay(
                "FortunerCar",
                "Assets/_Project/Models/Vehicles/Fortuner/fortuner_2021.fbx",
                Quaternion.identity,
                null,
                new Vector3(1.85f, 1.82f, 4.79f),
                new Vector3(0f, 0.91f, 0f),
                2180f, 2900f, 124f, true,
                customRemapper: fortunerMats
            );

            // 6. HiluxCar (Toyota Hilux)
            BuildVehicleShowcaseAndGameplay(
                "HiluxCar",
                "Assets/_Project/Models/Vehicles/Hilux/hilux.fbx",
                Quaternion.Euler(0f, 180f, 0f),
                null,
                new Vector3(1.85f, 1.80f, 5.30f),
                new Vector3(0f, 0.90f, 0f),
                2220f, 3000f, 118f, true
            );

            // 7. GypsyCar (Suzuki Gypsy 4x4)
            BuildVehicleShowcaseAndGameplay(
                "GypsyCar",
                "Assets/_Project/Models/Vehicles/Gypsy/Suzuki_Gypsy_2016.obj",
                Quaternion.Euler(-90f, 0f, 0f),
                null,
                new Vector3(1.54f, 1.85f, 4.05f),
                new Vector3(0f, 0.92f, 0f),
                1020f, 1850f, 112f, true
            );

            // 8. JimnyCar (Suzuki Jimny — real model.dae, Standard->URP + XZ centered!)
            BuildJimnyOnly();

            // 9. RaptorCar (labeled FORD ENDEAVOUR to match everest.fbx)
            BuildVehicleShowcaseAndGameplay(
                "RaptorCar",
                "Assets/_Project/Models/Vehicles/Endeavour/everest/everest.fbx",
                Quaternion.Euler(0f, 180f, 0f),
                null,
                new Vector3(1.86f, 1.84f, 4.89f),
                new Vector3(0f, 0.92f, 0f),
                2450f, 3400f, 130f, true
            );

            // 10. SafariCar (Tata Safari)
            BuildVehicleShowcaseAndGameplay(
                "SafariCar",
                "Assets/_Project/Models/Vehicles/Safari/safari.fbx",
                Quaternion.Euler(0f, 180f, 0f),
                null,
                new Vector3(1.89f, 1.78f, 4.66f),
                new Vector3(0f, 0.89f, 0f),
                1825f, 2600f, 118f, true
            );

            // 11. DusterCar (Renault Duster AWD)
            BuildVehicleShowcaseAndGameplay(
                "DusterCar",
                "Assets/_Project/Models/Vehicles/Duster/duster-11.fbx",
                Quaternion.identity,
                null,
                new Vector3(1.76f, 1.48f, 3.89f),
                new Vector3(0f, 0.84f, 0f),
                1480f, 2250f, 122f, true
            );

            // 12. G63Car (Mercedes-AMG G63)
            BuildVehicleShowcaseAndGameplay(
                "G63Car",
                "Assets/_Project/Models/Vehicles/G63/FINAL_MODEL_20.fbx",
                Quaternion.identity,
                null,
                new Vector3(1.91f, 1.72f, 4.43f),
                new Vector3(0f, 0.98f, 0f),
                2350f, 3250f, 134f, true
            );

            // 13. AltoCar (Maruti Alto 800)
            BuildVehicleShowcaseAndGameplay(
                "AltoCar",
                "Assets/_Project/Models/Vehicles/Alto800/Maruti 800 AC.fbx",
                Quaternion.identity,
                null,
                new Vector3(1.50f, 1.45f, 3.50f),
                new Vector3(0f, 0.72f, 0f),
                780f, 1250f, 118f, false,
                removePlaneChild: true
            );

            // 14. TharCar (Mahindra Thar — real 0627thar_.obj for Showcase too!)
            BuildVehicleShowcaseAndGameplay(
                "TharCar",
                "Assets/_Project/Models/Thar/0627thar_.obj",
                Quaternion.identity,
                null,
                new Vector3(1.85f, 1.85f, 4.30f),
                new Vector3(0f, 0.92f, 0f),
                1750f, 2400f, 110f, true
            );

            // 15. IsuzuCar — NO fallback; model not yet in Assets/_Project/Models/Vehicles/Isuzu/
            BuildVehicleShowcaseAndGameplay(
                "IsuzuCar",
                "Assets/_Project/Models/Vehicles/Isuzu/isuzu_dmax.fbx",
                Quaternion.identity,
                null,
                new Vector3(1.86f, 1.81f, 5.28f),
                new Vector3(0f, 0.90f, 0f),
                2050f, 2950f, 120f, true
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VehicleCatalogBuilder] Finished building catalog showcase and gameplay prefabs.");
        }

        [MenuItem("HillDrive/Catalog/Rebuild Jimny Only")]
        public static void BuildJimnyOnly()
        {
            if (!Directory.Exists(ShowcaseDir)) Directory.CreateDirectory(ShowcaseDir);
            if (!Directory.Exists(GameplayDir)) Directory.CreateDirectory(GameplayDir);
            if (!Directory.Exists(JimnyMatDir)) Directory.CreateDirectory(JimnyMatDir);

            var urpCache = new Dictionary<Material, Material>();
            BuildVehicleShowcaseAndGameplay(
                "JimnyCar",
                "Assets/_Project/Models/Vehicles/Jimny/model.dae",
                Quaternion.identity,
                null,
                new Vector3(1.64f, 1.72f, 3.65f),
                new Vector3(0f, 0.86f, 0f),
                1090f, 1950f, 114f, true,
                centerXz: true,
                urpConvertCache: urpCache
            );

            // Align JimnyCar WheelColliders to Jimny's short 2.24m wheelbase & 1.52m track
            string gpPath = $"{GameplayDir}/JimnyCar.prefab";
            var root = PrefabUtility.LoadPrefabContents(gpPath);
            if (root != null)
            {
                SetWheel(root, "WC_FL", new Vector3(-0.76f, 0.48f, 1.12f), 0.36f);
                SetWheel(root, "WC_FR", new Vector3(0.76f, 0.48f, 1.12f), 0.36f);
                SetWheel(root, "WC_RL", new Vector3(-0.76f, 0.48f, -1.12f), 0.36f);
                SetWheel(root, "WC_RR", new Vector3(0.76f, 0.48f, -1.12f), 0.36f);
                PrefabUtility.SaveAsPrefabAsset(root, gpPath);
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[VehicleCatalogBuilder] Rebuilt JimnyCar + Showcase_JimnyCar (converted {urpCache.Count} Standard->URP materials, XZ centered).");
        }

        private static void SetWheel(GameObject root, string wcName, Vector3 localPos, float radius)
        {
            foreach (var wc in root.GetComponentsInChildren<WheelCollider>(true))
            {
                if (wc.name == wcName)
                {
                    wc.transform.localPosition = localPos;
                    wc.radius = radius;
                    break;
                }
            }
        }

        private static Material ConvertStandardMaterialToUrp(Material src, Dictionary<Material, Material> cache)
        {
            if (src == null) return null;
            if (src.shader != null && src.shader.name == "Universal Render Pipeline/Lit") return src;
            if (cache.TryGetValue(src, out var cached)) return cached;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return src;

            string safeName = src.name.Replace("/", "_").Replace("\\", "_").Replace(":", "_");
            string matPath = $"{JimnyMatDir}/Mat_Jimny_{safeName}.mat";
            var dst = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (dst == null)
            {
                dst = new Material(lit);
                AssetDatabase.CreateAsset(dst, matPath);
            }

            Color col = src.HasProperty("_Color") ? src.GetColor("_Color") : Color.gray;
            Texture tex = src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
            string mn = src.name.ToLowerInvariant();
            if (mn.Contains("glass") || mn.Contains("translucent"))
            {
                col = new Color(0.06f, 0.09f, 0.12f, 1f);
                dst.SetFloat("_Smoothness", 0.95f);
                dst.SetFloat("_Metallic", 0.15f);
            }
            else if (mn.Contains("metal") || mn.Contains("chrome"))
            {
                dst.SetFloat("_Smoothness", 0.85f);
                dst.SetFloat("_Metallic", 0.80f);
            }
            else
            {
                dst.SetFloat("_Smoothness", 0.45f);
                dst.SetFloat("_Metallic", 0.10f);
            }

            dst.SetColor("_BaseColor", col);
            if (tex != null) dst.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(dst);
            cache[src] = dst;
            return dst;
        }

        private static Dictionary<string, Material> EnsureFortunerMaterials()
        {
            var dict = new Dictionary<string, Material>();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return dict;

            dict["paint"] = GetOrCreateMat(lit, $"{FortunerMatDir}/Mat_Fortuner_Paint.mat", new Color(0.92f, 0.93f, 0.95f), 0.25f, 0.85f);
            dict["black"] = GetOrCreateMat(lit, $"{FortunerMatDir}/Mat_Fortuner_BlackTrim.mat", new Color(0.08f, 0.08f, 0.09f), 0.10f, 0.35f);
            dict["chrome"] = GetOrCreateMat(lit, $"{FortunerMatDir}/Mat_Fortuner_Chrome.mat", new Color(0.84f, 0.86f, 0.88f), 0.92f, 0.90f);
            dict["glass"] = GetOrCreateMat(lit, $"{FortunerMatDir}/Mat_Fortuner_Glass.mat", new Color(0.06f, 0.09f, 0.12f), 0.15f, 0.95f);
            dict["tail"] = GetOrCreateMat(lit, $"{FortunerMatDir}/Mat_Fortuner_TailLight.mat", new Color(0.72f, 0.05f, 0.05f), 0.10f, 0.80f);
            dict["amber"] = GetOrCreateMat(lit, $"{FortunerMatDir}/Mat_Fortuner_Indicator.mat", new Color(0.92f, 0.52f, 0.04f), 0.10f, 0.80f);
            dict["leather"] = GetOrCreateMat(lit, $"{FortunerMatDir}/Mat_Fortuner_Leather.mat", new Color(0.16f, 0.13f, 0.11f), 0.02f, 0.28f);
            return dict;
        }

        private static Material GetOrCreateMat(Shader shader, string path, Color color, float metallic, float smoothness)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void RemapRendererMaterials(MeshRenderer mr, Material overrideBodyMat, Material fallbackTrimMat, Dictionary<string, Material> customRemapper, Dictionary<Material, Material> urpConvertCache = null)
        {
            var mats = mr.sharedMaterials;
            if (mats == null || mats.Length == 0) return;
            bool changed = false;

            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (urpConvertCache != null && m != null && m.shader != null && m.shader.name != "Universal Render Pipeline/Lit")
                {
                    mats[i] = ConvertStandardMaterialToUrp(m, urpConvertCache);
                    changed = true;
                    continue;
                }
                if (overrideBodyMat != null)
                {
                    mats[i] = overrideBodyMat;
                    changed = true;
                    continue;
                }

                if (customRemapper != null && customRemapper.Count > 0)
                {
                    string mn = m != null ? m.name.ToLowerInvariant() : "";
                    // Keep textured decal/stitch materials intact
                    Texture existingTex = m != null && m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                    if (existingTex == null)
                    {
                        if (mn.Contains("carpaint") || mn.Contains("paint")) mats[i] = customRemapper["paint"];
                        else if (mn.Contains("chrome")) mats[i] = customRemapper["chrome"];
                        else if (mn.Contains("glass") || mn.Contains("window")) mats[i] = customRemapper["glass"];
                        else if (mn.Contains("tailight") || mn.Contains("taillight")) mats[i] = customRemapper["tail"];
                        else if (mn.Contains("indicator") || mn.Contains("signal")) mats[i] = customRemapper["amber"];
                        else if (mn.Contains("leather")) mats[i] = customRemapper["leather"];
                        else mats[i] = customRemapper["black"];
                        changed = true;
                        continue;
                    }
                }

                if (fallbackTrimMat != null && m != null)
                {
                    Texture tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap")
                        : (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null);
                    string mn = m.name.ToLowerInvariant();
                    Color col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor")
                        : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.gray);
                    bool isPlainWhite = tex == null && col.r > 0.90f && col.g > 0.90f && col.b > 0.90f &&
                                        !mn.Contains("paint") && !mn.Contains("chrome") && !mn.Contains("white") &&
                                        !mn.Contains("glass") && !mn.Contains("headlight") && !mn.Contains("light");
                    if (m.name == "Default-Material" || m.name == "Lit" || isPlainWhite)
                    {
                        mats[i] = fallbackTrimMat;
                        changed = true;
                    }
                }
                else if (fallbackTrimMat != null && m == null)
                {
                    mats[i] = fallbackTrimMat;
                    changed = true;
                }
            }

            if (changed) mr.sharedMaterials = mats;
        }

        private static void BuildVehicleShowcaseAndGameplay(
            string carId,
            string modelPath,
            Quaternion modelRot,
            Material overrideBodyMat,
            Vector3 colSize,
            Vector3 colCenter,
            float mass,
            float torque,
            float maxSpeed,
            bool defaultAwd,
            bool removePlaneChild = false,
            Dictionary<string, Material> customRemapper = null,
            bool centerXz = false,
            Dictionary<Material, Material> urpConvertCache = null)
        {
            GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelPrefab == null)
            {
                Debug.LogWarning($"[VehicleCatalogBuilder] Model missing or unimported for {carId}: {modelPath} — skipping prefab build (NO fallback).");
                return;
            }

            // 1. Build Lightweight Visual-Only Showcase Prefab
            string showcasePath = $"{ShowcaseDir}/Showcase_{carId}.prefab";
            GameObject showcaseRoot = new GameObject($"Showcase_{carId}");
            GameObject showcaseModel = new GameObject("VisualModel");
            showcaseModel.transform.SetParent(showcaseRoot.transform, false);
            showcaseModel.transform.localPosition = Vector3.zero;
            showcaseModel.transform.localRotation = modelRot;
            showcaseModel.transform.localScale = Vector3.one;

            GameObject showcaseInner = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, showcaseModel.transform);
            showcaseInner.name = "ModelMesh";

            if (removePlaneChild)
            {
                var plane = showcaseInner.transform.Find("Plane");
                if (plane != null) Object.DestroyImmediate(plane.gameObject);
            }

            foreach (var col in showcaseRoot.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
            foreach (var rbS in showcaseRoot.GetComponentsInChildren<Rigidbody>(true))
                Object.DestroyImmediate(rbS);
            foreach (var aud in showcaseRoot.GetComponentsInChildren<AudioSource>(true))
                Object.DestroyImmediate(aud);
            foreach (var ps in showcaseRoot.GetComponentsInChildren<ParticleSystem>(true))
                Object.DestroyImmediate(ps);

            Material fallbackTrimMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_TharTrim.mat");
            foreach (var mr in showcaseModel.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null) continue;
                string n = mr.name.ToLowerInvariant();
                if (n.Contains("interior") || n.Contains("seat") || n.Contains("sits") || n.Contains("dashboard") ||
                    n.Contains("pedal") || n.Contains("caliper") || n.Contains("chassis_bottom") || n.Contains("lod1") || n.Contains("lod2"))
                {
                    Object.DestroyImmediate(mr.gameObject);
                    continue;
                }
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                RemapRendererMaterials(mr, overrideBodyMat, fallbackTrimMat, customRemapper, urpConvertCache);
            }

            NormalizeScaleAndGround(showcaseModel, colSize.z, centerXz);
            PrefabUtility.SaveAsPrefabAsset(showcaseRoot, showcasePath);
            Object.DestroyImmediate(showcaseRoot);

            // Preserve TharCar.prefab's native Model_ReplaceableHere/Thar_Body rig
            if (carId == "TharCar") return;

            // 2. Build Gameplay Prefab in Resources/Vehicles/<carId>.prefab
            string gameplayPath = $"{GameplayDir}/{carId}.prefab";
            GameObject baseThar = AssetDatabase.LoadAssetAtPath<GameObject>($"{GameplayDir}/TharCar.prefab");
            GameObject gameplayRoot = baseThar != null ? (GameObject)PrefabUtility.InstantiatePrefab(baseThar) : new GameObject(carId);
            gameplayRoot.name = carId;
            gameplayRoot.tag = "Player";

            var oldModelHolder = gameplayRoot.transform.Find("Model_ReplaceableHere");
            if (oldModelHolder != null) Object.DestroyImmediate(oldModelHolder.gameObject);

            var oldVisual = gameplayRoot.transform.Find("VisualModel") ?? gameplayRoot.transform.Find("ModelRoot");
            if (oldVisual != null) Object.DestroyImmediate(oldVisual.gameObject);

            // Destroy Thar's separate WheelVisuals on non-Thar cars so zero Thar meshes remain inside
            var wheelVisuals = gameplayRoot.transform.Find("WheelVisuals");
            if (wheelVisuals != null) Object.DestroyImmediate(wheelVisuals.gameObject);

            GameObject gameplayModel = new GameObject("VisualModel");
            gameplayModel.transform.SetParent(gameplayRoot.transform, false);
            gameplayModel.transform.localPosition = Vector3.zero;
            gameplayModel.transform.localRotation = modelRot;
            gameplayModel.transform.localScale = Vector3.one;

            GameObject gameplayInner = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, gameplayModel.transform);
            gameplayInner.name = "ModelMesh";

            if (removePlaneChild)
            {
                var plane = gameplayInner.transform.Find("Plane");
                if (plane != null) Object.DestroyImmediate(plane.gameObject);
            }

            foreach (var childCol in gameplayModel.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(childCol);

            foreach (var mr in gameplayModel.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null) continue;
                RemapRendererMaterials(mr, overrideBodyMat, fallbackTrimMat, customRemapper, urpConvertCache);
            }

            NormalizeScaleAndGround(gameplayModel, colSize.z, centerXz);

            var rb = gameplayRoot.GetComponent<Rigidbody>();
            if (rb != null) rb.mass = mass;

            var boxCol = gameplayRoot.GetComponent<BoxCollider>();
            if (boxCol != null)
            {
                float clearedHeight = Mathf.Max(0.8f, colSize.y - 0.42f);
                boxCol.size = new Vector3(colSize.x, clearedHeight, colSize.z);
                boxCol.center = new Vector3(colCenter.x, 0.42f + clearedHeight * 0.5f, colCenter.z);
            }

            var carCtrl = gameplayRoot.GetComponent<CarController>();
            if (carCtrl != null)
            {
                var ctrlSo = new SerializedObject(carCtrl);
                var torqueProp = ctrlSo.FindProperty("maxMotorTorque");
                if (torqueProp != null) torqueProp.floatValue = torque;
                var speedProp = ctrlSo.FindProperty("topSpeedKmh");
                if (speedProp != null) speedProp.floatValue = maxSpeed;
                ctrlSo.ApplyModifiedProperties();
            }

            PrefabUtility.SaveAsPrefabAsset(gameplayRoot, gameplayPath);
            Object.DestroyImmediate(gameplayRoot);
        }

        private static void NormalizeScaleAndGround(GameObject model, float targetLengthZ, bool centerXz = false)
        {
            if (model == null) return;
            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) return;

            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                combined.Encapsulate(renderers[i].bounds);

            if (combined.size.z > 0.0001f && targetLengthZ > 0.5f)
            {
                float ratio = targetLengthZ / combined.size.z;
                if (Mathf.Abs(ratio - 1f) > 0.05f)
                {
                    model.transform.localScale *= ratio;
                    combined = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                        combined.Encapsulate(renderers[i].bounds);
                }
            }

            Vector3 pos = model.transform.localPosition;
            if (centerXz)
            {
                pos.x -= combined.center.x;
                pos.z -= combined.center.z;
            }
            if (Mathf.Abs(combined.min.y) > 0.005f)
            {
                pos.y -= combined.min.y;
            }
            model.transform.localPosition = pos;
        }
    }
}
