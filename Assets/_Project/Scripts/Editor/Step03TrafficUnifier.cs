#if UNITY_EDITOR
using HillDrive.Gameplay.Traffic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;

namespace HillDrive.Editor
{
    public static class Step03TrafficUnifier
    {
        private const string ConfigFolder = "Assets/Resources/TrafficConfigs";

        [MenuItem("HillDrive/Traffic/Unify Canonical Traffic Across All 5 Maps")]
        public static void UnifyAllMaps()
        {
            if (!AssetDatabase.IsValidFolder(ConfigFolder))
                AssetDatabase.CreateFolder("Assets/Resources", "TrafficConfigs");

            var ukCfg = CreateOrUpdateConfig("TrafficConfig_Uttarakhand", 1.0f, 8, 0.75f, 20f, 36f, 160f, 240f);
            var bugCfg = CreateOrUpdateConfig("TrafficConfig_JoshimathBugyal", 0.9f, 6, 0.75f, 18f, 34f, 155f, 230f);
            var devCfg = CreateOrUpdateConfig("TrafficConfig_Devprayag", 0.8f, 5, 0.70f, 18f, 32f, 145f, 220f);
            var nainiCfg = CreateOrUpdateConfig("TrafficConfig_HaldwaniNainital", 0.85f, 6, 0.75f, 20f, 36f, 150f, 220f);
            var hillCfg = CreateOrUpdateConfig("TrafficConfig_HillDrive", 0.75f, 5, 0.70f, 20f, 36f, 150f, 220f);

            IntegrateScene("Assets/_Project/Scenes/UttarakhandRoute.unity", ukCfg);
            IntegrateScene("Assets/_Project/Scenes/JoshimathBugyalRoute.unity", bugCfg);
            IntegrateScene("Assets/_Project/Scenes/DevprayagRoute.unity", devCfg);
            IntegrateScene("Assets/_Project/Scenes/HaldwaniNainital.unity", nainiCfg);
            IntegrateScene("Assets/_Project/Scenes/HillDrive.unity", hillCfg);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step03] Unified canonical EncounterDirector + RoadData + MapTrafficConfigSO across all 5 gameplay maps!");
        }

        private static MapTrafficConfigSO CreateOrUpdateConfig(string name, float density, int maxActive, float oncomingPct, float minKmh, float maxKmh, float spawnM, float despawnM)
        {
            string path = $"{ConfigFolder}/{name}.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<MapTrafficConfigSO>(path);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<MapTrafficConfigSO>();
                AssetDatabase.CreateAsset(cfg, path);
            }
            cfg.trafficDensity = density;
            cfg.maxActiveTraffic = maxActive;
            cfg.oncomingPercentage = oncomingPct;
            cfg.minSpeedKmh = minKmh;
            cfg.maxSpeedKmh = maxKmh;
            cfg.spawnDistanceMeters = spawnM;
            cfg.despawnDistanceMeters = despawnM;
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static void IntegrateScene(string scenePath, MapTrafficConfigSO cfg)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Disable any legacy SingleLaneTrafficManager in scene (preserve assets, remove duplicate authority)
            foreach (var slm in Object.FindObjectsByType<SingleLaneTrafficManager>(FindObjectsInactive.Include))
            {
                slm.enabled = false;
                slm.gameObject.SetActive(false);
                EditorUtility.SetDirty(slm.gameObject);
            }

            var spline = Object.FindAnyObjectByType<SplineContainer>();
            var terrain = Object.FindAnyObjectByType<Terrain>();

            var roadData = Object.FindAnyObjectByType<RoadData>();
            var director = Object.FindAnyObjectByType<EncounterDirector>();

            if (roadData == null)
            {
                var go = director != null ? director.gameObject : new GameObject("ModernTrafficSystem");
                roadData = go.AddComponent<RoadData>();
                var soRd = new SerializedObject(roadData);
                var spProp = soRd.FindProperty("roadSpline");
                if (spProp != null && spline != null) spProp.objectReferenceValue = spline;
                var terProp = soRd.FindProperty("mountainTerrain");
                if (terProp != null && terrain != null) terProp.objectReferenceValue = terrain;
                soRd.ApplyModifiedPropertiesWithoutUndo();
                roadData.AutoGeneratePassingBays();
            }

            if (Object.FindAnyObjectByType<PassingBayRegistry>() == null)
            {
                roadData.gameObject.AddComponent<PassingBayRegistry>();
            }

            if (director == null)
            {
                director = roadData.gameObject.AddComponent<EncounterDirector>();
            }

            var soDir = new SerializedObject(director);
            var rdProp = soDir.FindProperty("roadData");
            if (rdProp != null) rdProp.objectReferenceValue = roadData;
            var cfgProp = soDir.FindProperty("mapTrafficConfig");
            if (cfgProp != null) cfgProp.objectReferenceValue = cfg;
            soDir.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
#endif
