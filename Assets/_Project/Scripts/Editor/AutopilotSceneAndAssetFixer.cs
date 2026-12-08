using System.Collections.Generic;
using System.IO;
using System.Text;
using HillDrive.Audio;
using HillDrive.CameraSystem;
using HillDrive.Environment;
using HillDrive.Gameplay;
using HillDrive.Gameplay.Traffic;
using HillDrive.InputSystem;
using HillDrive.Progression;
using HillDrive.UI;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HillDrive.Editor
{
    public static class AutopilotSceneAndAssetFixer
    {
        [MenuItem("HillDrive/Run Autopilot Scene & Asset Fixes")]
        public static void RunAllFixesMenu()
        {
            Debug.Log(RunAllFixes());
        }

        public static string RunAllFixes()
        {
            var sb = new StringBuilder();
            string origScene = SceneManager.GetActiveScene().path;

            sb.AppendLine(CreateMissionAssets());
            sb.AppendLine(FixAudioConfigs());
            sb.AppendLine(FixTrafficPrefabsAudio());
            sb.AppendLine(FixAll13VehiclePrefabsAndSpecs());
            sb.AppendLine(FixAll5GameplayScenes());
            sb.AppendLine(FixMainMenuSettingsPanel());

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(origScene) && File.Exists(origScene))
                EditorSceneManager.OpenScene(origScene, OpenSceneMode.Single);

            return sb.ToString();
        }

        private static string CreateMissionAssets()
        {
            string dir = "Assets/Resources/Missions";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            CreateMission(dir, "mission_first_summit", "First Summit", "Complete any mountain route to the summit.", MissionType.CompleteRoute, "", 1f, 250, 200);
            CreateMission(dir, "mission_uttarakhand_clean", "Alaknanda Clean Ascent", "Complete UttarakhandRoute with 0 respawns.", MissionType.NoFallClimb, "UttarakhandRoute", 1f, 400, 350);
            CreateMission(dir, "mission_devprayag_speed", "Devprayag Sprint", "Reach DevprayagRoute summit under 240 seconds.", MissionType.TimeTrial, "DevprayagRoute", 240f, 450, 400);
            CreateMission(dir, "mission_nainital_climb", "Nainital Climber", "Complete HaldwaniNainital route.", MissionType.CompleteRoute, "HaldwaniNainital", 1f, 350, 300);
            CreateMission(dir, "mission_bugyal_clean", "Bugyal Master", "Complete JoshimathBugyalRoute with 0 respawns.", MissionType.NoFallClimb, "JoshimathBugyalRoute", 1f, 500, 450);
            CreateMission(dir, "mission_distance_25km", "Himalayan Explorer", "Drive a total of 25 km across Uttarakhand.", MissionType.DistanceMilestone, "", 25f, 600, 500);
            return "[Missions] Created/updated 6 MissionConfigSO assets in Assets/Resources/Missions";
        }

        private static void CreateMission(string dir, string id, string title, string desc, MissionType type, string scene, float target, int coins, int xp)
        {
            string path = $"{dir}/{id}.asset";
            var so = AssetDatabase.LoadAssetAtPath<MissionConfigSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<MissionConfigSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.missionId = id;
            so.title = title;
            so.description = desc;
            so.missionType = type;
            so.targetSceneName = scene;
            so.targetValue = target;
            so.rewardCoins = coins;
            so.rewardXP = xp;
            EditorUtility.SetDirty(so);
        }

        private static string FixAudioConfigs()
        {
            var configs = Resources.LoadAll<VehicleAudioConfigSO>("AudioConfigs");
            int cleared = 0;
            foreach (var cfg in configs)
            {
                if (cfg == null) continue;
                if (cfg.gearShiftClip != null && cfg.gearShiftClip.name.Contains("Impact"))
                {
                    cfg.gearShiftClip = null;
                    EditorUtility.SetDirty(cfg);
                    cleared++;
                }
            }
            return $"[AudioConfigs] Cleared Impact_Thud gearShiftClip on {cleared}/{configs.Length} configs";
        }

        private static string FixTrafficPrefabsAudio()
        {
            string[] guids = AssetDatabase.FindAssets("Traffic_ t:Prefab", new[] { "Assets/_Project/Prefabs/Environment" });
            int fixedPrefabs = 0;
            foreach (var g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                bool changed = false;
                foreach (var src in root.GetComponentsInChildren<AudioSource>(true))
                {
                    if (src.playOnAwake)
                    {
                        src.playOnAwake = false;
                        changed = true;
                    }
                }
                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    fixedPrefabs++;
                }
                PrefabUtility.UnloadPrefabContents(root);
            }
            return $"[TrafficPrefabs] Disabled playOnAwake on {fixedPrefabs}/{guids.Length} traffic prefabs";
        }

        private static string FixAll13VehiclePrefabsAndSpecs()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Vehicles" });
            int fixedCount = 0;

            foreach (var g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;

                string carId = Path.GetFileNameWithoutExtension(path);
                bool changed = false;

                // 1. Disable playOnAwake on all prefab AudioSources
                foreach (var src in root.GetComponentsInChildren<AudioSource>(true))
                {
                    if (src.playOnAwake)
                    {
                        src.playOnAwake = false;
                        changed = true;
                    }
                }

                // 2. Strip all-null serialized light arrays on non-Thar prefabs
                var lc = root.GetComponent<CarLightsController>();
                if (lc != null && !carId.Contains("TharCar"))
                {
                    var so = new SerializedObject(lc);
                    foreach (string field in new[] { "headlightRenderers", "brakeLightRenderers", "reverseLightRenderers" })
                    {
                        var prop = so.FindProperty(field);
                        if (prop != null && prop.arraySize > 0)
                        {
                            bool anyValid = false;
                            for (int i = 0; i < prop.arraySize; i++)
                                if (prop.GetArrayElementAtIndex(i).objectReferenceValue != null) { anyValid = true; break; }
                            if (!anyValid)
                            {
                                prop.arraySize = 0;
                                changed = true;
                            }
                        }
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                // 3. Assign matching CarSpecSO from Resources/CarSpecs & calibrate FPV offset from exact local bounds
                var car = root.GetComponent<CarController>();
                var spec = VehicleCatalog.LoadCarSpec(carId);
                if (car != null && spec != null)
                {
                    var so = new SerializedObject(car);
                    var sp = so.FindProperty("carSpec");
                    if (sp != null && sp.objectReferenceValue != spec)
                    {
                        sp.objectReferenceValue = spec;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        changed = true;
                    }

                    // Calibrate per-vehicle Indian RHD driver eye position from local MeshFilter bounds
                    Bounds b = ComputeLocalBounds(root.transform);
                    float eyeX = Mathf.Clamp(b.extents.x * 0.30f, 0.24f, 0.38f);
                    float eyeY = Mathf.Clamp(b.max.y * 0.75f, 1.16f, 1.62f);
                    float eyeZ = Mathf.Clamp(b.max.z * 0.28f, 0.45f, 0.92f);
                    spec.fpvCameraLocalOffset = new Vector3(eyeX, eyeY, eyeZ);
                    spec.fpvCameraLocalEuler = new Vector3(3f, 0f, 0f);
                    spec.cockpitFov = 68f;
                    EditorUtility.SetDirty(spec);
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    fixedCount++;
                }
                PrefabUtility.UnloadPrefabContents(root);
            }

            return $"[Vehicles] Fixed Audio/Lights/CarSpec/FPV across {guids.Length} vehicle prefabs (saved {fixedCount} prefabs)";
        }

        private static Bounds ComputeLocalBounds(Transform root)
        {
            Bounds b = new Bounds(Vector3.up * 0.9f, new Vector3(1.8f, 1.6f, 4.1f));
            bool hasB = false;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled || mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 c = root.InverseTransformPoint(mf.transform.TransformPoint(mb.center));
                Vector3 s = Vector3.Scale(mb.size, mf.transform.lossyScale);
                Bounds lb = new Bounds(c, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
                if (!hasB) { b = lb; hasB = true; } else b.Encapsulate(lb);
            }
            return b;
        }

        private static Material GetOrCreateWeatherMat(string matName, Color col)
        {
            string dir = "Assets/_Project/Materials";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string path = $"{dir}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static string FixAll5GameplayScenes()
        {
            var sb = new StringBuilder();
            var rainMat = GetOrCreateWeatherMat("Mat_Weather_Rain", new Color(0.78f, 0.86f, 0.96f, 0.45f));
            var snowMat = GetOrCreateWeatherMat("Mat_Weather_Snow", new Color(0.96f, 0.98f, 1.0f, 0.72f));

            // Load traffic prefabs for EncounterDirector
            string[] tGuids = AssetDatabase.FindAssets("Traffic_ t:Prefab", new[] { "Assets/_Project/Prefabs/Environment" });
            var trafficList = new List<GameObject>();
            foreach (var tg in tGuids)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(tg));
                if (go != null) trafficList.Add(go);
            }

            var sceneConfigs = new (string path, string configName)[]
            {
                ("Assets/_Project/Scenes/UttarakhandRoute.unity", "TrafficConfig_Uttarakhand"),
                ("Assets/_Project/Scenes/JoshimathBugyalRoute.unity", "TrafficConfig_JoshimathBugyal"),
                ("Assets/_Project/Scenes/DevprayagRoute.unity", "TrafficConfig_Devprayag"),
                ("Assets/_Project/Scenes/HaldwaniNainital.unity", "TrafficConfig_HaldwaniNainital"),
                ("Assets/_Project/Scenes/HillDrive.unity", "TrafficConfig_HillDrive")
            };

            foreach (var (sPath, cfgName) in sceneConfigs)
            {
                var scene = EditorSceneManager.OpenScene(sPath, OpenSceneMode.Single);
                bool dirty = false;

                // 1. Fix Weather_RainVFX & Weather_SnowVFX null materials
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (r.name == "Weather_RainVFX" && (r.sharedMaterial == null))
                    {
                        r.sharedMaterial = rainMat;
                        dirty = true;
                    }
                    else if (r.name == "Weather_SnowVFX" && (r.sharedMaterial == null))
                    {
                        r.sharedMaterial = snowMat;
                        dirty = true;
                    }
                }

                // 2. Disable playOnAwake on all scene AudioSources (HornAudio, Audio_Engine, Background_Ambient_Wind)
                foreach (var src in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (src.playOnAwake)
                    {
                        src.playOnAwake = false;
                        dirty = true;
                    }
                }

                // 3. Deactivate legacy SingleLaneTrafficManager if EncounterDirector exists
                var ed = Object.FindAnyObjectByType<EncounterDirector>();
                if (ed != null)
                {
                    foreach (var legacy in Object.FindObjectsByType<SingleLaneTrafficManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        if (legacy.gameObject != ed.gameObject && legacy.gameObject.activeSelf)
                        {
                            legacy.gameObject.SetActive(false);
                            dirty = true;
                        }
                    }

                    // Wire mapTrafficConfig & trafficPrefabs
                    var cfg = Resources.Load<MapTrafficConfigSO>($"TrafficConfigs/{cfgName}");
                    var edSo = new SerializedObject(ed);
                    if (cfg != null)
                    {
                        var cfgProp = edSo.FindProperty("mapTrafficConfig");
                        if (cfgProp != null && cfgProp.objectReferenceValue != cfg)
                        {
                            cfgProp.objectReferenceValue = cfg;
                            dirty = true;
                        }
                    }
                    var prefProp = edSo.FindProperty("trafficPrefabs");
                    if (prefProp != null && prefProp.arraySize == 0 && trafficList.Count > 0)
                    {
                        prefProp.arraySize = trafficList.Count;
                        for (int i = 0; i < trafficList.Count; i++)
                            prefProp.GetArrayElementAtIndex(i).objectReferenceValue = trafficList[i];
                        dirty = true;
                    }
                    edSo.ApplyModifiedPropertiesWithoutUndo();
                }

                // 4. Fix JoshimathBugyalRoute missing CarInputProvider (MAP-001)
                if (scene.name == "JoshimathBugyalRoute" && Object.FindAnyObjectByType<CarInputProvider>(FindObjectsInactive.Include) == null)
                {
                    var inputGo = new GameObject("CarInputController");
                    var inp = inputGo.AddComponent<CarInputProvider>();
                    WireCarInputProviderInScene(inp);
                    var hud = Object.FindAnyObjectByType<DriveHudController>(FindObjectsInactive.Include);
                    if (hud != null)
                    {
                        var hudSo = new SerializedObject(hud);
                        var ipProp = hudSo.FindProperty("inputProvider");
                        if (ipProp != null) { ipProp.objectReferenceValue = inp; hudSo.ApplyModifiedPropertiesWithoutUndo(); }
                    }
                    dirty = true;
                    sb.AppendLine("  [MAP-001 FIXED] Added & wired CarInputController in JoshimathBugyalRoute");
                }

                // 5. Reduce mobile GPU light shadow overhead on auxiliary non-directional lights
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (l.type != LightType.Directional && l.shadows != LightShadows.None)
                    {
                        l.shadows = LightShadows.None;
                        dirty = true;
                    }
                }

                if (dirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveOpenScenes();
                }
                sb.AppendLine($"  [Scene] {scene.name}: saved={dirty}");
            }

            return "[Scenes]\n" + sb;
        }

        private static void WireCarInputProviderInScene(CarInputProvider inp)
        {
            var so = new SerializedObject(inp);
            so.FindProperty("targetCar").objectReferenceValue = Object.FindAnyObjectByType<CarController>(FindObjectsInactive.Include);
            so.FindProperty("cameraManager").objectReferenceValue = Object.FindAnyObjectByType<CameraManager>(FindObjectsInactive.Include);
            so.FindProperty("weatherController").objectReferenceValue = Object.FindAnyObjectByType<WeatherAndAtmosphereController>(FindObjectsInactive.Include);
            so.FindProperty("routeProgress").objectReferenceValue = Object.FindAnyObjectByType<RouteProgressManager>(FindObjectsInactive.Include);
            so.FindProperty("hudController").objectReferenceValue = Object.FindAnyObjectByType<DriveHudController>(FindObjectsInactive.Include);
            so.FindProperty("steeringWheel").objectReferenceValue = Object.FindAnyObjectByType<TouchSteeringWheel>(FindObjectsInactive.Include);

            foreach (var hb in Object.FindObjectsByType<HoldButton>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                switch (hb.name)
                {
                    case "GasButton": so.FindProperty("gasButton").objectReferenceValue = hb; break;
                    case "BrakeButton": so.FindProperty("brakeButton").objectReferenceValue = hb; break;
                    case "ReverseButton": so.FindProperty("reverseButton").objectReferenceValue = hb; break;
                    case "HandbrakeButton": so.FindProperty("handbrakeButton").objectReferenceValue = hb; break;
                    case "HornButton": so.FindProperty("hornButton").objectReferenceValue = hb; break;
                    case "LeftSteerButton": so.FindProperty("steerLeftButton").objectReferenceValue = hb; break;
                    case "RightSteerButton": so.FindProperty("steerRightButton").objectReferenceValue = hb; break;
                }
            }

            var sw = Object.FindAnyObjectByType<TouchSteeringWheel>(FindObjectsInactive.Include);
            if (sw != null)
            {
                so.FindProperty("steeringWheelGraphicRoot").objectReferenceValue = sw.gameObject;
                if (sw.transform.parent != null)
                    so.FindProperty("steeringSideRoot").objectReferenceValue = sw.transform.parent.GetComponent<RectTransform>();
            }
            var gas = GameObject.Find("GasButton");
            if (gas != null && gas.transform.parent != null)
                so.FindProperty("pedalsSideRoot").objectReferenceValue = gas.transform.parent.GetComponent<RectTransform>();

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string FixMainMenuSettingsPanel()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            GameObject setPanel = null;
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                if (go.name == "SetPanel" && go.scene.IsValid()) { setPanel = go; break; }

            if (setPanel == null) return "[MainMenu] SetPanel not found";

            // Ensure SetPanel buttons do not collide when OncomingTrafficToggleBtn is created
            var vlg = setPanel.GetComponent<VerticalLayoutGroup>();
            if (vlg == null)
            {
                var steerBtn = setPanel.transform.Find("SteerSideBtn");
                if (steerBtn != null)
                {
                    var rt = steerBtn.GetComponent<RectTransform>();
                    if (rt != null) rt.anchoredPosition = new Vector2(0f, 60f);
                }
                var qualBtn = setPanel.transform.Find("QualityBtn");
                if (qualBtn != null)
                {
                    var rt = qualBtn.GetComponent<RectTransform>();
                    if (rt != null) rt.anchoredPosition = new Vector2(0f, -160f);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveOpenScenes();
                return "[MainMenu] Adjusted SetPanel button Y-spacing to prevent OncomingTrafficToggleBtn overlap";
            }
            return "[MainMenu] SetPanel already uses VerticalLayoutGroup";
        }
    }
}
