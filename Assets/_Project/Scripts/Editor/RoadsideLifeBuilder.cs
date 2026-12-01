using System.Collections.Generic;
using System.IO;
using HillDrive.Environment;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace HillDrive.Editor
{
    /// <summary>
    /// Phase 7: Roadside Life Builder for Uttarakhand mountain route.
    /// Spawns authentic Himalayan roadside environment:
    /// 1. Three traditional mountain village settlements (Shivpuri Flank, Byasi Valley, Kodiyala Ridge)
    ///    with multi-story slate-roof stone cottages, wooden balconies, and hillside stepped placement.
    /// 2. Stepped terraced fields (khet) cascading along village mountain slopes.
    /// 3. Five-color Buddhist/Himalayan prayer flag strings (lungta) at high mountain pass crests, shrines, and village portals.
    /// 4. Roadside mandirs / temple shrines with saffron flags at scenic hairpin bends.
    /// 5. Clustered Deodar pine & Buransh trees batched for mobile performance.
    /// 6. Interactive livestock obstacles (Pahadi cow & mountain goat) standing on the single-lane road
    ///    that force the driver to slow down and trot to the shoulder when honked at.
    /// </summary>
    public static class RoadsideLifeBuilder
    {
        public const string CottagePrefab = "Assets/_Project/Prefabs/Environment/PahadiCottage.prefab";
        public const string TemplePrefab = "Assets/_Project/Prefabs/Environment/PahadiTempleShrine.prefab";
        public const string FlagsPrefab = "Assets/_Project/Prefabs/Environment/PrayerFlagString.prefab";
        public const string TerracePrefab = "Assets/_Project/Prefabs/Environment/TerracedFieldRiser.prefab";
        public const string PinePrefab = "Assets/_Project/Prefabs/Environment/DeodarPine.prefab";
        public const string BuranshPrefab = "Assets/_Project/Prefabs/Environment/BuranshTree.prefab";
        public const string CowPrefab = "Assets/_Project/Prefabs/Environment/PahadiCow.prefab";
        public const string GoatPrefab = "Assets/_Project/Prefabs/Environment/MountainGoat.prefab";

        [MenuItem("HillDrive/Phase 7 Roadside Life & Atmosphere")]
        public static void BuildAllRoadsideLife()
        {
            var terrain = Terrain.activeTerrain;
            var container = Object.FindAnyObjectByType<SplineContainer>();
            if (container == null || terrain == null)
            {
                Debug.LogError("[HillDrive] SplineContainer or Terrain missing in active scene!");
                return;
            }

            var spline = container.Spline;

            // Remove existing RoadsideLifeRoot
            var existing = GameObject.Find("RoadsideLifeRoot");
            if (existing != null) Object.DestroyImmediate(existing);

            var root = new GameObject("RoadsideLifeRoot");
            var roadRoot = GameObject.Find("MountainRoadRoot");
            if (roadRoot != null) root.transform.SetParent(roadRoot.transform, false);

            // 1. Village 1: Shivpuri Mountain Flank (Knot 12 - 14)
            BuildVillage1Shivpuri(root.transform, terrain, spline);

            // 2. Village 2: Byasi Valley Hamlet (Knot 22 - 24)
            BuildVillage2Byasi(root.transform, terrain, spline);

            // 3. Village 3: Kodiyala Mountain Ridge (Knot 43 - 45)
            BuildVillage3Kodiyala(root.transform, terrain, spline);

            // 4. High Mountain Pass Prayer Flags & Scenic Shrines
            BuildMountainPassPrayerFlags(root.transform, terrain, spline);

            // 5. Clustered Himalayan Pine & Rhododendron Forest Groves
            BuildPineForestGroves(root.transform, terrain, spline);

            // 6. Ensure Ambience and Weather Controllers in Scene
            EnsureAtmosphereControllers(roadRoot != null ? roadRoot.transform : root.transform);

            EditorUtility.SetDirty(terrain.terrainData);
            AssetDatabase.SaveAssets();
            Debug.Log("[HillDrive] Successfully built Phase 7 Roadside Life, Villages, Terraced Fields, Prayer Flags, and Livestock Obstacles!");
        }

        private static void BuildVillage1Shivpuri(Transform parent, Terrain terrain, Spline spline)
        {
            var villageObj = new GameObject("Village_1_ShivpuriFlank");
            villageObj.transform.SetParent(parent, false);

            var cottagePr = AssetDatabase.LoadAssetAtPath<GameObject>(CottagePrefab);
            var terracePr = AssetDatabase.LoadAssetAtPath<GameObject>(TerracePrefab);
            var templePr = AssetDatabase.LoadAssetAtPath<GameObject>(TemplePrefab);
            var flagsPr = AssetDatabase.LoadAssetAtPath<GameObject>(FlagsPrefab);
            var cowPr = AssetDatabase.LoadAssetAtPath<GameObject>(CowPrefab);
            var pinePr = AssetDatabase.LoadAssetAtPath<GameObject>(PinePrefab);

            // Road center at Knot 13
            Vector3 p13 = (Vector3)spline[13].Position;
            Vector3 pNext = (Vector3)spline[14].Position;
            Vector3 pPrev = (Vector3)spline[12].Position;
            Vector3 fwd = new Vector3(pNext.x - pPrev.x, 0, pNext.z - pPrev.z).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized; // Left (-right) is uphill hill slope

            // 1. Terraced Cottages along Shivpuri roadside slope and valley terrace
            float[] offsetsZ = { -32f, -10f, 16f, 38f };
            float[] offsetsX = { -7.8f, 6.8f, -8.4f, 7.2f };
            float[] rotY = { 24f, -165f, 15f, -155f };

            for (int i = 0; i < offsetsZ.Length; i++)
            {
                float lateralOffset = offsetsX[i];
                Vector3 pos = p13 + fwd * offsetsZ[i] + right * lateralOffset;
                pos.y = terrain.SampleHeight(pos);

                if (cottagePr != null)
                {
                    var house = (GameObject)PrefabUtility.InstantiatePrefab(cottagePr, villageObj.transform);
                    house.transform.position = pos;
                    house.transform.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, rotY[i], 0f);
                }

                // Terrace retaining step in front of / below cottage
                if (terracePr != null && i < 3)
                {
                    Vector3 tPos = pos + (lateralOffset > 0 ? right * 2.5f : -right * 1.5f);
                    tPos.y = terrain.SampleHeight(tPos);
                    var tObj = (GameObject)PrefabUtility.InstantiatePrefab(terracePr, villageObj.transform);
                    tObj.transform.position = tPos;
                    tObj.transform.rotation = Quaternion.LookRotation(fwd);
                }
            }

            // 2. Roadside Temple Shrine on Scenic Curve
            if (templePr != null)
            {
                Vector3 templePos = p13 + fwd * (-22f) + right * 5.2f; // on valley ledge
                templePos.y = terrain.SampleHeight(templePos);
                var shrine = (GameObject)PrefabUtility.InstantiatePrefab(templePr, villageObj.transform);
                shrine.transform.position = templePos;
                shrine.transform.rotation = Quaternion.LookRotation(-right);
            }

            // 3. Prayer Flags strung across road at Village Portal
            if (flagsPr != null)
            {
                Vector3 flagPos = p13 + fwd * (-38f);
                flagPos.y = terrain.SampleHeight(flagPos);
                var flags = (GameObject)PrefabUtility.InstantiatePrefab(flagsPr, villageObj.transform);
                flags.transform.position = flagPos;
                flags.transform.rotation = Quaternion.LookRotation(fwd);
            }

            // 4. Roadside Pine Clump
            if (pinePr != null)
            {
                for (int t = 0; t < 5; t++)
                {
                    Vector3 treePos = p13 + fwd * (t * 18f - 28f) + (-right) * (14f + (t % 2) * 5f);
                    treePos.y = terrain.SampleHeight(treePos);
                    var tree = (GameObject)PrefabUtility.InstantiatePrefab(pinePr, villageObj.transform);
                    tree.transform.position = treePos;
                    tree.transform.rotation = Quaternion.Euler(0f, t * 73f, 0f);
                    tree.transform.localScale = Vector3.one * Random.Range(0.85f, 1.25f);
                }
            }

            // 5. LIVESTOCK OBSTACLE 1: Pahadi Cow on Road Lane (forces player to slow down & honk)
            if (cowPr != null)
            {
                Vector3 cowPos = p13 + fwd * 4.0f + right * 0.25f; // standing on center lane
                cowPos.y = terrain.SampleHeight(cowPos);
                var cow = (GameObject)PrefabUtility.InstantiatePrefab(cowPr, villageObj.transform);
                cow.transform.position = cowPos;
                cow.transform.rotation = Quaternion.LookRotation(-fwd) * Quaternion.Euler(0f, 18f, 0f); // facing oncoming player
            }
        }

        private static void BuildVillage2Byasi(Transform parent, Terrain terrain, Spline spline)
        {
            var villageObj = new GameObject("Village_2_ByasiValley");
            villageObj.transform.SetParent(parent, false);

            var cottagePr = AssetDatabase.LoadAssetAtPath<GameObject>(CottagePrefab);
            var terracePr = AssetDatabase.LoadAssetAtPath<GameObject>(TerracePrefab);
            var templePr = AssetDatabase.LoadAssetAtPath<GameObject>(TemplePrefab);
            var flagsPr = AssetDatabase.LoadAssetAtPath<GameObject>(FlagsPrefab);
            var pinePr = AssetDatabase.LoadAssetAtPath<GameObject>(PinePrefab);

            Vector3 p23 = (Vector3)spline[23].Position;
            Vector3 pNext = (Vector3)spline[24].Position;
            Vector3 pPrev = (Vector3)spline[22].Position;
            Vector3 fwd = new Vector3(pNext.x - pPrev.x, 0, pNext.z - pPrev.z).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized; // Left (-right) is uphill hill slope

            // 1. Mountain Cottages along Byasi descent slope
            float[] offsetsZ = { -28f, -6f, 18f, 42f };
            float[] offsetsX = { -7.6f, 6.5f, -8.2f, 7.0f };
            float[] rotY = { 20f, -160f, 10f, -150f };

            for (int i = 0; i < offsetsZ.Length; i++)
            {
                float lateralOffset = offsetsX[i];
                Vector3 pos = p23 + fwd * offsetsZ[i] + right * lateralOffset;
                pos.y = terrain.SampleHeight(pos);

                if (cottagePr != null)
                {
                    var house = (GameObject)PrefabUtility.InstantiatePrefab(cottagePr, villageObj.transform);
                    house.transform.position = pos;
                    house.transform.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, rotY[i], 0f);
                }

                // Stepped agricultural crop terrace risers (khet)
                if (terracePr != null)
                {
                    Vector3 tPos = pos + (lateralOffset > 0 ? right * 2.5f : -right * 1.5f);
                    tPos.y = terrain.SampleHeight(tPos);
                    var tObj = (GameObject)PrefabUtility.InstantiatePrefab(terracePr, villageObj.transform);
                    tObj.transform.position = tPos;
                    tObj.transform.rotation = Quaternion.LookRotation(fwd);
                }
            }

            // 2. Roadside Shrine
            if (templePr != null)
            {
                Vector3 templePos = p23 + fwd * 8.0f + right * 5.0f;
                templePos.y = terrain.SampleHeight(templePos);
                var shrine = (GameObject)PrefabUtility.InstantiatePrefab(templePr, villageObj.transform);
                shrine.transform.position = templePos;
                shrine.transform.rotation = Quaternion.LookRotation(-right);
            }

            // 3. Prayer Flags
            if (flagsPr != null)
            {
                Vector3 flagPos = p23 + fwd * (-20f);
                flagPos.y = terrain.SampleHeight(flagPos);
                var flags = (GameObject)PrefabUtility.InstantiatePrefab(flagsPr, villageObj.transform);
                flags.transform.position = flagPos;
                flags.transform.rotation = Quaternion.LookRotation(fwd);
            }

            // 4. Pines
            if (pinePr != null)
            {
                for (int t = 0; t < 6; t++)
                {
                    Vector3 treePos = p23 + fwd * (t * 16f - 35f) + (-right) * (28f + (t % 3) * 5f);
                    treePos.y = terrain.SampleHeight(treePos);
                    var tree = (GameObject)PrefabUtility.InstantiatePrefab(pinePr, villageObj.transform);
                    tree.transform.position = treePos;
                    tree.transform.rotation = Quaternion.Euler(0f, t * 59f, 0f);
                }
            }
        }

        private static void BuildVillage3Kodiyala(Transform parent, Terrain terrain, Spline spline)
        {
            var villageObj = new GameObject("Village_3_KodiyalaRidge");
            villageObj.transform.SetParent(parent, false);

            var cottagePr = AssetDatabase.LoadAssetAtPath<GameObject>(CottagePrefab);
            var terracePr = AssetDatabase.LoadAssetAtPath<GameObject>(TerracePrefab);
            var templePr = AssetDatabase.LoadAssetAtPath<GameObject>(TemplePrefab);
            var flagsPr = AssetDatabase.LoadAssetAtPath<GameObject>(FlagsPrefab);
            var goatPr = AssetDatabase.LoadAssetAtPath<GameObject>(GoatPrefab);
            var pinePr = AssetDatabase.LoadAssetAtPath<GameObject>(PinePrefab);

            Vector3 p44 = (Vector3)spline[44].Position;
            Vector3 pNext = (Vector3)spline[45].Position;
            Vector3 pPrev = (Vector3)spline[43].Position;
            Vector3 fwd = new Vector3(pNext.x - pPrev.x, 0, pNext.z - pPrev.z).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized; // Left (-right) is uphill hill slope

            // 1. High Plateau Cottages
            float[] offsetsZ = { -30f, -8f, 16f, 38f };
            float[] offsetsX = { -7.2f, 6.4f, -7.8f, 6.8f };
            float[] rotY = { 20f, -165f, 12f, -150f };

            for (int i = 0; i < offsetsZ.Length; i++)
            {
                float lateralOffset = offsetsX[i];
                Vector3 pos = p44 + fwd * offsetsZ[i] + right * lateralOffset;
                pos.y = terrain.SampleHeight(pos);

                if (cottagePr != null)
                {
                    var house = (GameObject)PrefabUtility.InstantiatePrefab(cottagePr, villageObj.transform);
                    house.transform.position = pos;
                    house.transform.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, rotY[i], 0f);
                }

                if (terracePr != null && i < 3)
                {
                    Vector3 tPos = pos + (lateralOffset > 0 ? right * 2.2f : -right * 1.5f);
                    tPos.y = terrain.SampleHeight(tPos);
                    var tObj = (GameObject)PrefabUtility.InstantiatePrefab(terracePr, villageObj.transform);
                    tObj.transform.position = tPos;
                    tObj.transform.rotation = Quaternion.LookRotation(fwd);
                }
            }

            // 2. High Pass Temple Shrine
            if (templePr != null)
            {
                Vector3 templePos = p44 + fwd * (-15f) + right * 5.4f;
                templePos.y = terrain.SampleHeight(templePos);
                var shrine = (GameObject)PrefabUtility.InstantiatePrefab(templePr, villageObj.transform);
                shrine.transform.position = templePos;
                shrine.transform.rotation = Quaternion.LookRotation(-right);
            }

            // 3. Prayer Flags
            if (flagsPr != null)
            {
                Vector3 flagPos = p44 + fwd * (-36f);
                flagPos.y = terrain.SampleHeight(flagPos);
                var flags = (GameObject)PrefabUtility.InstantiatePrefab(flagsPr, villageObj.transform);
                flags.transform.position = flagPos;
                flags.transform.rotation = Quaternion.LookRotation(fwd);
            }

            // 4. LIVESTOCK OBSTACLE 2: Mountain Goats on Kodiyala Pass
            if (goatPr != null)
            {
                // Mother Goat standing on road
                Vector3 goatPos = p44 + fwd * 6.0f - right * 0.4f;
                goatPos.y = terrain.SampleHeight(goatPos);
                var goat1 = (GameObject)PrefabUtility.InstantiatePrefab(goatPr, villageObj.transform);
                goat1.transform.position = goatPos;
                goat1.transform.rotation = Quaternion.LookRotation(-fwd) * Quaternion.Euler(0f, -25f, 0f);

                // Small kid goat on edge
                Vector3 kidPos = goatPos + (-right) * 1.5f + fwd * 1.2f;
                kidPos.y = terrain.SampleHeight(kidPos);
                var goat2 = (GameObject)PrefabUtility.InstantiatePrefab(goatPr, villageObj.transform);
                goat2.transform.position = kidPos;
                goat2.transform.rotation = Quaternion.LookRotation(-fwd) * Quaternion.Euler(0f, 15f, 0f);
                goat2.transform.localScale = Vector3.one * 0.75f;
            }

            // 5. High Altitude Pines
            if (pinePr != null)
            {
                for (int t = 0; t < 6; t++)
                {
                    Vector3 treePos = p44 + fwd * (t * 18f - 40f) + (-right) * (26f + (t % 2) * 7f);
                    treePos.y = terrain.SampleHeight(treePos);
                    var tree = (GameObject)PrefabUtility.InstantiatePrefab(pinePr, villageObj.transform);
                    tree.transform.position = treePos;
                    tree.transform.rotation = Quaternion.Euler(0f, t * 67f, 0f);
                    tree.transform.localScale = Vector3.one * Random.Range(0.75f, 1.15f);
                }
            }
        }

        private static void BuildMountainPassPrayerFlags(Transform parent, Terrain terrain, Spline spline)
        {
            var passesObj = new GameObject("MountainPasses_LungtaFlags");
            passesObj.transform.SetParent(parent, false);

            var flagsPr = AssetDatabase.LoadAssetAtPath<GameObject>(FlagsPrefab);
            var templePr = AssetDatabase.LoadAssetAtPath<GameObject>(TemplePrefab);
            if (flagsPr == null) return;

            // Strategic High Himalayan Passes / Viewpoints:
            // Knot 1 (Start Valley Portal), Knot 49 (Ridge 2 Crest Pass), Knot 70 (Ridge 3 Hairpin Crest), Knot 82 (High Summit)
            int[] passKnots = { 1, 49, 70, 82 };

            foreach (int k in passKnots)
            {
                if (k >= spline.Count) continue;
                Vector3 pos = (Vector3)spline[k].Position;
                Vector3 pNext = (Vector3)spline[Mathf.Min(spline.Count - 1, k + 1)].Position;
                Vector3 pPrev = (Vector3)spline[Mathf.Max(0, k - 1)].Position;
                Vector3 fwd = new Vector3(pNext.x - pPrev.x, 0, pNext.z - pPrev.z).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                // Prayer flag string across the road
                Vector3 flagPos = pos;
                flagPos.y = terrain.SampleHeight(flagPos);
                var flags = (GameObject)PrefabUtility.InstantiatePrefab(flagsPr, passesObj.transform);
                flags.name = $"PrayerFlags_Pass_Knot_{k}";
                flags.transform.position = flagPos;
                flags.transform.rotation = Quaternion.LookRotation(fwd);

                // Small roadside shrine at high pass crest
                if (templePr != null && (k == 49 || k == 82))
                {
                    Vector3 shrinePos = pos + right * (k == 49 ? -5.5f : 5.5f);
                    shrinePos.y = terrain.SampleHeight(shrinePos);
                    var shrine = (GameObject)PrefabUtility.InstantiatePrefab(templePr, passesObj.transform);
                    shrine.name = $"HighPass_Shrine_Knot_{k}";
                    shrine.transform.position = shrinePos;
                    shrine.transform.rotation = Quaternion.LookRotation(right);
                }
            }
        }

        private static void BuildPineForestGroves(Transform parent, Terrain terrain, Spline spline)
        {
            var grovesObj = new GameObject("HimalayanForestGroves");
            grovesObj.transform.SetParent(parent, false);

            var pinePr = AssetDatabase.LoadAssetAtPath<GameObject>(PinePrefab);
            var buranshPr = AssetDatabase.LoadAssetAtPath<GameObject>(BuranshPrefab);
            if (pinePr == null && buranshPr == null) return;

            // Clustered grove knots along the 7km route (spaced out to avoid dense overdraw)
            int[] groveKnots = { 4, 8, 17, 31, 38, 51, 64, 75 };

            var rng = new System.Random(12345);

            foreach (int k in groveKnots)
            {
                if (k >= spline.Count) continue;
                Vector3 center = (Vector3)spline[k].Position;
                Vector3 pNext = (Vector3)spline[Mathf.Min(spline.Count - 1, k + 1)].Position;
                Vector3 pPrev = (Vector3)spline[Mathf.Max(0, k - 1)].Position;
                Vector3 fwd = new Vector3(pNext.x - pPrev.x, 0, pNext.z - pPrev.z).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                // Sample which side is uphill
                float hLeft = terrain.SampleHeight(center - right * 14f);
                float hRight = terrain.SampleHeight(center + right * 14f);
                Vector3 uphillDir = hLeft > hRight ? -right : right;

                int treeCount = 5;
                for (int t = 0; t < treeCount; t++)
                {
                    float distZ = (float)(rng.NextDouble() * 32.0 - 16.0);
                    float distX = (float)(rng.NextDouble() * 12.0 + 16.0); // 16m - 28m on hillside slope
                    Vector3 treePos = center + fwd * distZ + uphillDir * distX;
                    treePos.y = terrain.SampleHeight(treePos);

                    GameObject prefab = (t % 3 == 0 && buranshPr != null) ? buranshPr : pinePr;
                    if (prefab == null) continue;

                    var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, grovesObj.transform);
                    tree.transform.position = treePos;
                    tree.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                    float s = Mathf.Lerp(0.85f, 1.30f, (float)rng.NextDouble());
                    tree.transform.localScale = Vector3.one * s;
                }
            }
        }

        private static void EnsureAtmosphereControllers(Transform parent)
        {
            // 1. Weather and Atmosphere Controller
            var weather = Object.FindAnyObjectByType<WeatherAndAtmosphereController>();
            if (weather == null)
            {
                var weatherGo = new GameObject("WeatherAndAtmosphereController");
                weatherGo.transform.SetParent(parent, false);
                weather = weatherGo.AddComponent<WeatherAndAtmosphereController>();
            }

            // 2. Ambience Audio Controller
            var ambience = Object.FindAnyObjectByType<HimalayanAmbienceController>();
            if (ambience == null)
            {
                var ambGo = new GameObject("HimalayanAmbienceController");
                ambGo.transform.SetParent(parent, false);
                ambience = ambGo.AddComponent<HimalayanAmbienceController>();
            }

            // Wire audio clips in Ambience Controller
            var so = new SerializedObject(ambience);
            WireClip(so, "windLoopClip", "Assets/_Project/Audio/Wind_Mountain_Loop.wav");
            WireClip(so, "birdsLoopClip", "Assets/_Project/Audio/Birds_Himalayan_Loop.wav");
            WireClip(so, "riverRumbleClip", "Assets/_Project/Audio/River_Distant_Rumble.wav");
            WireClip(so, "shoulderCrunchClip", "Assets/_Project/Audio/Shoulder_Gravel_Loop.wav");
            WireClip(so, "edgeWarningClip", "Assets/_Project/Audio/Cliff_Edge_Warning_Beep.wav");
            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire weather controller to ambience
            var weatherSo = new SerializedObject(weather);
            var ambProp = weatherSo.FindProperty("ambienceController");
            if (ambProp != null) ambProp.objectReferenceValue = ambience;
            weatherSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireClip(SerializedObject so, string propertyName, string assetPath)
        {
            var prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
                if (clip != null) prop.objectReferenceValue = clip;
            }
        }
    }
}
