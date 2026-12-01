using System.Collections.Generic;
using HillDrive.CameraSystem;
using HillDrive.Environment;
using HillDrive.Gameplay;
using HillDrive.Gameplay.Traffic;
using HillDrive.InputSystem;
using HillDrive.UI;
using HillDrive.Vehicle;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Splines;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace HillDrive.Editor
{
    /// <summary>
    /// Builds TharCar prefab (with FPV cockpit + rotating 3D steering wheel, lights, diesel/horn audio),
    /// RouteProgressManager (visible checkpoint gates), OncomingTrafficCars, WeatherController,
    /// multi-rig CameraManager, and clean HUD + collapsible Quick Settings Drawer.
    /// </summary>
    public static class CarAndUiBuilder
    {
        public const string TharObjPath = "Assets/_Project/Models/Thar/0627thar_.obj";
        public const string CarPrefabPath = "Assets/_Project/Prefabs/TharCar.prefab";

        [MenuItem("HillDrive/4. Build Car Prefab, Touch UI & Camera")]
        public static void BuildCarUiAndCamera()
        {
            ProceduralAssetFactory.EnsureDirectories();

            GameObject carPrefab = CreateOrUpdateCarPrefab();

            DestroyExistingByName("TharCar");
            DestroyExistingByName("HillDriveCanvas");
            DestroyExistingByName("CarInputController");
            DestroyExistingByName("GameSystems");
            DestroyExistingByName("EventSystem");

            MountainRoadGenerator.TryGetStartPose(out Vector3 startPos, out Quaternion startRot);
            GameObject carInstance = (GameObject)PrefabUtility.InstantiatePrefab(carPrefab);
            carInstance.name = "TharCar";
            carInstance.transform.SetPositionAndRotation(startPos, startRot);

            CarController carController = carInstance.GetComponent<CarController>();
            FuelSystem fuelSystem = carInstance.GetComponent<FuelSystem>();
            CarLightsController carLights = carInstance.GetComponent<CarLightsController>();
            CarEffectsController carEffects = carInstance.GetComponent<CarEffectsController>();
            SurfaceDetector surfaceDetector = carInstance.GetComponent<SurfaceDetector>();
            if (surfaceDetector == null) surfaceDetector = carInstance.AddComponent<SurfaceDetector>();
            surfaceDetector.InitializeWheelSlots();

            // Phase 6: Water Wading & River Crossing Handler
            WaterWadingHandler waterWading = carInstance.GetComponent<WaterWadingHandler>();
            if (waterWading == null) waterWading = carInstance.AddComponent<WaterWadingHandler>();

            // Camera + modular multi-rig CameraManager (Chase, Hood, FPV)
            CameraManager cameraManager = BuildCameraManager(carController, startPos, startRot);

            // Gameplay Systems (PlayerVehicleSpawner + RouteProgressManager + WeatherController + Oncoming Traffic)
            var systemsGo = new GameObject("GameSystems");
            systemsGo.AddComponent<PlayerVehicleSpawner>();
            var routeProgress = BuildRouteProgress(systemsGo.transform, carController);
            var weatherCtrl = BuildWeatherController(systemsGo.transform, carController, carLights);
            SpawnOncomingTraffic(systemsGo.transform);

            // Clean UI Canvas + Quick Settings Drawer + Input + HUD + Cliff Edge Detector
            BuildTouchUiAndInput(carController, surfaceDetector, waterWading, fuelSystem, carLights, carEffects, cameraManager, weatherCtrl, routeProgress);

            // Subtle mountain wind so engine & car sounds stand out
            var wind = GameObject.Find("Background_Ambient_Wind");
            if (wind == null)
            {
                var windPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Audio/Background_Ambient_Wind.prefab");
                if (windPrefab != null)
                {
                    wind = (GameObject)PrefabUtility.InstantiatePrefab(windPrefab);
                    wind.name = "Background_Ambient_Wind";
                }
            }
            if (wind != null)
            {
                foreach (var src in wind.GetComponentsInChildren<AudioSource>(true))
                {
                    src.volume = 0.07f;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[HillDrive] Built TharCar (with FPV cockpit + horn), traffic, checkpoint gates, and clean drawer HUD.");
        }

        private static GameObject CreateOrUpdateCarPrefab()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material bodyMat = ProceduralAssetFactory.GetOrCreateMaterial("Assets/_Project/Materials/Mat_TharBody.mat", urpLit, new Color(0.66f, 0.11f, 0.11f), 0.65f, true);
            Material trimMat = ProceduralAssetFactory.GetOrCreateMaterial("Assets/_Project/Materials/Mat_TharTrim.mat", urpLit, new Color(0.11f, 0.11f, 0.12f), 0.25f, true);
            Material tireMat = ProceduralAssetFactory.GetOrCreateMaterial("Assets/_Project/Materials/Mat_TharTire.mat", urpLit, new Color(0.09f, 0.09f, 0.10f), 0.15f, true);
            Material rimMat = ProceduralAssetFactory.GetOrCreateMaterial("Assets/_Project/Materials/Mat_TharRim.mat", urpLit, new Color(0.68f, 0.70f, 0.73f), 0.80f, true);
            Material glassMat = ProceduralAssetFactory.GetOrCreateMaterial("Assets/_Project/Materials/Mat_TharGlass.mat", urpLit, new Color(0.08f, 0.13f, 0.17f), 0.90f, true);
            Material lightMat = ProceduralAssetFactory.GetOrCreateMaterial("Assets/_Project/Materials/Mat_TharLights.mat", urpLit, new Color(0.95f, 0.92f, 0.82f), 0.85f, true);

            var root = new GameObject("TharCar");
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1750f;
            rb.linearDamping = 0.04f;
            rb.angularDamping = 0.22f;

            var bodyCollider = root.AddComponent<BoxCollider>();
            bodyCollider.center = new Vector3(0f, 1.08f, 0f);
            bodyCollider.size = new Vector3(1.80f, 1.15f, 3.85f);

            var modelHolder = new GameObject("Model_ReplaceableHere");
            modelHolder.transform.SetParent(root.transform, false);

            var wheelsHolder = new GameObject("WheelVisuals");
            wheelsHolder.transform.SetParent(root.transform, false);

            Transform visFL = null, visFR = null, visRL = null, visRR = null;
            Vector3 posFL = new Vector3(-0.84f, 0.42f, 1.32f);
            Vector3 posFR = new Vector3(0.84f, 0.42f, 1.32f);
            Vector3 posRL = new Vector3(-0.82f, 0.42f, -1.10f);
            Vector3 posRR = new Vector3(0.82f, 0.42f, -1.10f);
            float wheelRadius = 0.42f;

            var headRenderers = new List<Renderer>();
            var brakeRenderers = new List<Renderer>();
            var reverseRenderers = new List<Renderer>();

            GameObject tharAsset = AssetDatabase.LoadAssetAtPath<GameObject>(TharObjPath);
            if (tharAsset != null)
            {
                GameObject tharInst = Object.Instantiate(tharAsset);
                tharInst.name = "Thar_Body";
                tharInst.transform.SetParent(modelHolder.transform, false);

                const float scale = 0.14f;
                tharInst.transform.localScale = Vector3.one * scale;
                tharInst.transform.localPosition = new Vector3(0.02f, 0.045f, 0f);

                var renderers = tharInst.GetComponentsInChildren<MeshRenderer>(true);
                var flMeshes = new List<Transform>();
                var frMeshes = new List<Transform>();
                var rlMeshes = new List<Transform>();
                var rrMeshes = new List<Transform>();

                foreach (var mr in renderers)
                {
                    string n = mr.gameObject.name;
                    if (n.Contains("polySurface745") || n.Contains("pCylinder27"))
                    {
                        mr.sharedMaterial = n.Contains("pCylinder") ? rimMat : tireMat;
                        flMeshes.Add(mr.transform);
                    }
                    else if (n.Contains("polySurface743") || n.Contains("pCylinder28"))
                    {
                        mr.sharedMaterial = n.Contains("pCylinder") ? rimMat : tireMat;
                        frMeshes.Add(mr.transform);
                    }
                    else if (n.Contains("polySurface707") || n.Contains("pCylinder30"))
                    {
                        mr.sharedMaterial = n.Contains("pCylinder") ? rimMat : tireMat;
                        rlMeshes.Add(mr.transform);
                    }
                    else if (n.Contains("polySurface784") || n.Contains("pCylinder29"))
                    {
                        mr.sharedMaterial = n.Contains("pCylinder") ? rimMat : tireMat;
                        rrMeshes.Add(mr.transform);
                    }
                    else if (n.Contains("polySurface254") || n.Contains("polySurface327") || n.Contains("polySurface284") || n.Contains("polySurface354") || n.Contains("polySurface250") || n.Contains("polySurface323"))
                    {
                        mr.sharedMaterial = lightMat;
                        headRenderers.Add(mr);
                    }
                    else if (n.Contains("polySurface257") || n.Contains("polySurface330") || n.Contains("pSphere8") || n.Contains("pSphere9"))
                    {
                        mr.sharedMaterial = lightMat;
                        brakeRenderers.Add(mr);
                    }
                    else if (n.Contains("polySurface255") || n.Contains("polySurface328"))
                    {
                        mr.sharedMaterial = lightMat;
                        reverseRenderers.Add(mr);
                    }
                    else
                    {
                        mr.sharedMaterial = ClassifyTharBodyMaterial(mr, bodyMat, trimMat, glassMat, rimMat);
                    }
                }

                visFL = BuildWheelPivot("WheelVisual_FL", wheelsHolder.transform, flMeshes, out posFL, out float rFL);
                visFR = BuildWheelPivot("WheelVisual_FR", wheelsHolder.transform, frMeshes, out posFR, out _);
                visRL = BuildWheelPivot("WheelVisual_RL", wheelsHolder.transform, rlMeshes, out posRL, out _);
                visRR = BuildWheelPivot("WheelVisual_RR", wheelsHolder.transform, rrMeshes, out posRR, out _);
                if (rFL > 0.2f && rFL < 0.8f) wheelRadius = rFL;

                // Combine static Thar body meshes per material (cuts ~70 draw calls down to ~6!)
                CombineStaticCarMeshesPerMaterial(tharInst, modelHolder.transform, headRenderers, brakeRenderers, reverseRenderers);
            }
            else
            {
                CreatePrimitiveBodyPlaceholder(modelHolder.transform, bodyMat, trimMat);
                visFL = CreatePrimitiveWheel("WheelVisual_FL", wheelsHolder.transform, posFL, wheelRadius, tireMat);
                visFR = CreatePrimitiveWheel("WheelVisual_FR", wheelsHolder.transform, posFR, wheelRadius, tireMat);
                visRL = CreatePrimitiveWheel("WheelVisual_RL", wheelsHolder.transform, posRL, wheelRadius, tireMat);
                visRR = CreatePrimitiveWheel("WheelVisual_RR", wheelsHolder.transform, posRR, wheelRadius, tireMat);
            }

            var wcRoot = new GameObject("WheelColliders");
            wcRoot.transform.SetParent(root.transform, false);
            WheelCollider wcFL = CreateWheelCollider("WC_FL", wcRoot.transform, posFL, wheelRadius);
            WheelCollider wcFR = CreateWheelCollider("WC_FR", wcRoot.transform, posFR, wheelRadius);
            WheelCollider wcRL = CreateWheelCollider("WC_RL", wcRoot.transform, posRL, wheelRadius);
            WheelCollider wcRR = CreateWheelCollider("WC_RR", wcRoot.transform, posRR, wheelRadius);

            var car = root.AddComponent<CarController>();
            var so = new SerializedObject(car);
            SetAxle(so, "frontLeft", wcFL, visFL, true);
            SetAxle(so, "frontRight", wcFR, visFR, true);
            SetAxle(so, "rearLeft", wcRL, visRL, false);
            SetAxle(so, "rearRight", wcRR, visRR, false);
            so.ApplyModifiedPropertiesWithoutUndo();

            var fuel = root.AddComponent<FuelSystem>();
            var custom = root.AddComponent<CarCustomizationApplier>();
            var custSo = new SerializedObject(custom);
            custSo.FindProperty("bodyMaterial").objectReferenceValue = bodyMat;
            custSo.FindProperty("carController").objectReferenceValue = car;
            custSo.ApplyModifiedPropertiesWithoutUndo();

            SetupCockpitInterior(root, car, trimMat, rimMat);
            SetupCarLights(root, headRenderers, brakeRenderers, reverseRenderers);
            SetupCarEffects(root, posRL, posRR);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, CarPrefabPath);
            if (!System.IO.Directory.Exists("Assets/Resources/Vehicles"))
                System.IO.Directory.CreateDirectory("Assets/Resources/Vehicles");
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Vehicles/TharCar.prefab");
            Object.DestroyImmediate(root);
            return saved;
        }

        internal static void SetupCockpitInterior(GameObject root, CarController car, Material trimMat, Material rimMat)
        {
            var cockpit = new GameObject("CockpitInterior");
            cockpit.transform.SetParent(root.transform, false);

            // Sleek dashboard cowl visible in FPV view (-0.34, 1.42, -0.02)
            var dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dash.name = "DashboardCowl";
            dash.transform.SetParent(cockpit.transform, false);
            dash.transform.localPosition = new Vector3(0f, 1.07f, 0.56f);
            dash.transform.localScale = new Vector3(1.26f, 0.22f, 0.36f);
            Object.DestroyImmediate(dash.GetComponent<Collider>());
            dash.GetComponent<Renderer>().sharedMaterial = trimMat;

            var wheelPivot = new GameObject("CockpitSteeringWheel");
            wheelPivot.transform.SetParent(cockpit.transform, false);
            wheelPivot.transform.localPosition = new Vector3(0.34f, 1.25f, 0.42f);
            wheelPivot.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);

            var hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "WheelHub";
            hub.transform.SetParent(wheelPivot.transform, false);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hub.transform.localScale = new Vector3(0.08f, 0.03f, 0.08f);
            Object.DestroyImmediate(hub.GetComponent<Collider>());
            hub.GetComponent<Renderer>().sharedMaterial = rimMat;

            // Segmented steering rim ring (12 segments) + 3 spokes
            int segs = 12;
            float r = 0.16f;
            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.name = $"Rim_{i}";
                seg.transform.SetParent(wheelPivot.transform, false);
                seg.transform.localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                seg.transform.localScale = new Vector3(0.026f, 0.095f, 0.026f);
                Object.DestroyImmediate(seg.GetComponent<Collider>());
                seg.GetComponent<Renderer>().sharedMaterial = trimMat;
            }

            for (int s = 0; s < 3; s++)
            {
                float a = s == 0 ? 180f : (s == 1 ? 0f : -90f);
                float rad = a * Mathf.Deg2Rad;
                var spoke = GameObject.CreatePrimitive(PrimitiveType.Cube);
                spoke.name = $"Spoke_{s}";
                spoke.transform.SetParent(wheelPivot.transform, false);
                spoke.transform.localPosition = new Vector3(Mathf.Cos(rad) * r * 0.5f, Mathf.Sin(rad) * r * 0.5f, 0f);
                spoke.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                spoke.transform.localScale = new Vector3(r, 0.024f, 0.018f);
                Object.DestroyImmediate(spoke.GetComponent<Collider>());
                spoke.GetComponent<Renderer>().sharedMaterial = rimMat;
            }

            // Speedometer dial + live needle positioned inside upper steering wheel window for clear FPV visibility
            var dialFace = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dialFace.name = "SpeedDialFace";
            dialFace.transform.SetParent(cockpit.transform, false);
            dialFace.transform.localPosition = new Vector3(0.34f, 1.34f, 0.54f);
            dialFace.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            dialFace.transform.localScale = new Vector3(0.11f, 0.01f, 0.11f);
            Object.DestroyImmediate(dialFace.GetComponent<Collider>());
            dialFace.GetComponent<Renderer>().sharedMaterial = trimMat;

            var needlePivot = new GameObject("SpeedNeedlePivot");
            needlePivot.transform.SetParent(cockpit.transform, false);
            needlePivot.transform.localPosition = new Vector3(0.34f, 1.34f, 0.525f);
            var needleBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            needleBar.transform.SetParent(needlePivot.transform, false);
            needleBar.transform.localPosition = new Vector3(0f, 0.022f, 0f);
            needleBar.transform.localScale = new Vector3(0.008f, 0.044f, 0.006f);
            Object.DestroyImmediate(needleBar.GetComponent<Collider>());
            Material needleMat = ProceduralAssetFactory.GetOrCreateMaterial(
                "Assets/_Project/Materials/Mat_NeedleRed.mat", Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"), new Color(0.98f, 0.25f, 0.14f), 0.4f, false);
            needleBar.GetComponent<Renderer>().sharedMaterial = needleMat;

            var anim = cockpit.AddComponent<CockpitDashboardAnimator>();
            var so = new SerializedObject(anim);
            so.FindProperty("car").objectReferenceValue = car;
            so.FindProperty("steeringWheelMesh").objectReferenceValue = wheelPivot.transform;
            so.FindProperty("speedNeedleMesh").objectReferenceValue = needlePivot.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CombineStaticCarMeshesPerMaterial(
            GameObject tharInst,
            Transform modelHolder,
            List<Renderer> headRenderers,
            List<Renderer> brakeRenderers,
            List<Renderer> reverseRenderers)
        {
            var exclude = new HashSet<Renderer>();
            foreach (var r in headRenderers) exclude.Add(r);
            foreach (var r in brakeRenderers) exclude.Add(r);
            foreach (var r in reverseRenderers) exclude.Add(r);

            var buckets = new Dictionary<Material, List<CombineInstance>>();
            foreach (var mr in tharInst.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (exclude.Contains(mr)) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || mr.sharedMaterial == null) continue;

                if (!buckets.TryGetValue(mr.sharedMaterial, out var list))
                {
                    list = new List<CombineInstance>();
                    buckets[mr.sharedMaterial] = list;
                }
                list.Add(new CombineInstance
                {
                    mesh = mf.sharedMesh,
                    transform = modelHolder.worldToLocalMatrix * mr.transform.localToWorldMatrix
                });
                mr.enabled = false;
            }

            var batched = new GameObject("TharBody_Batched");
            batched.transform.SetParent(modelHolder, false);
            int idx = 0;
            foreach (var kv in buckets)
            {
                var mesh = new Mesh
                {
                    name = $"TharBatched_{kv.Key.name}_{idx}",
                    indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
                };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                AssetDatabase.CreateAsset(mesh, $"Assets/_Project/Models/Thar/Mesh_TharBatched_{idx++}.asset");

                var go = new GameObject(mesh.name);
                go.transform.SetParent(batched.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
            }
        }

        internal static void SetupCarLights(GameObject root, List<Renderer> headRenderers, List<Renderer> brakeRenderers, List<Renderer> reverseRenderers)
        {
            var lightsHolder = new GameObject("HeadlightBeams");
            lightsHolder.transform.SetParent(root.transform, false);

            Light[] spots = new Light[2];
            float[] xOffsets = { -0.56f, 0.55f };
            for (int i = 0; i < 2; i++)
            {
                var lGo = new GameObject(i == 0 ? "Headlight_L" : "Headlight_R");
                lGo.transform.SetParent(lightsHolder.transform, false);
                lGo.transform.localPosition = new Vector3(xOffsets[i], 1.05f, 1.75f);
                lGo.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
                var l = lGo.AddComponent<Light>();
                l.type = LightType.Spot;
                l.range = 42f;
                l.spotAngle = 58f;
                l.intensity = 18f;
                l.color = new Color(1f, 0.95f, 0.84f);
                l.shadows = LightShadows.None;
                l.enabled = false;
                spots[i] = l;
            }

            var ctrl = root.AddComponent<CarLightsController>();
            var so = new SerializedObject(ctrl);
            AssignRendererArray(so.FindProperty("headlightRenderers"), headRenderers);
            AssignRendererArray(so.FindProperty("brakeLightRenderers"), brakeRenderers);
            AssignRendererArray(so.FindProperty("reverseLightRenderers"), reverseRenderers);
            var beamProp = so.FindProperty("headlightBeams");
            beamProp.arraySize = spots.Length;
            for (int i = 0; i < spots.Length; i++)
                beamProp.GetArrayElementAtIndex(i).objectReferenceValue = spots[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignRendererArray(SerializedProperty prop, List<Renderer> list)
        {
            prop.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        }

        private static CameraManager BuildCameraManager(CarController carController, Vector3 startPos, Quaternion startRot)
        {
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.farClipPlane = 950f;
            mainCam.transform.position = startPos - (startRot * Vector3.forward) * 5.6f + Vector3.up * 2.4f;
            mainCam.transform.LookAt(startPos + Vector3.up * 1.0f);

            foreach (var old in mainCam.GetComponents<FixedAnchorCameraRig>())
                Object.DestroyImmediate(old);

            var chase = mainCam.GetComponent<ChaseCameraController>() ?? mainCam.gameObject.AddComponent<ChaseCameraController>();
            chase.SetTarget(carController);

            // FPV Cockpit Camera (eye position at driver headrest, 5 deg pitch down, 74 deg FOV)
            var fpv = mainCam.gameObject.AddComponent<FixedAnchorCameraRig>();
            fpv.Configure(carController, new Vector3(0.33f, 1.28f, -0.18f), new Vector3(5f, 0f, 0f), 74f, 82f);

            var camMgr = mainCam.GetComponent<CameraManager>() ?? mainCam.gameObject.AddComponent<CameraManager>();
            var so = new SerializedObject(camMgr);
            so.FindProperty("targetCar").objectReferenceValue = carController;
            var modes = so.FindProperty("modes");
            modes.arraySize = 2;
            SetCameraMode(modes.GetArrayElementAtIndex(0), "CHASE", chase);
            SetCameraMode(modes.GetArrayElementAtIndex(1), "FPV", fpv);
            so.FindProperty("activeIndex").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();

            return camMgr;
        }

        [MenuItem("HillDrive/Camera/Configure FPV Camera in Active Scene")]
        public static void ConfigureActiveCamera()
        {
            var mainCam = Camera.main;
            if (mainCam == null) return;
            foreach (var old in mainCam.GetComponents<FixedAnchorCameraRig>())
                Object.DestroyImmediate(old);
            var chase = mainCam.GetComponent<ChaseCameraController>() ?? mainCam.gameObject.AddComponent<ChaseCameraController>();
            var fpv = mainCam.gameObject.AddComponent<FixedAnchorCameraRig>();
            var car = Object.FindAnyObjectByType<CarController>();
            fpv.Configure(car, new Vector3(0.33f, 1.28f, -0.18f), new Vector3(5f, 0f, 0f), 74f, 82f);
            var camMgr = mainCam.GetComponent<CameraManager>() ?? mainCam.gameObject.AddComponent<CameraManager>();
            var so = new SerializedObject(camMgr);
            so.FindProperty("targetCar").objectReferenceValue = car;
            var modes = so.FindProperty("modes");
            modes.arraySize = 2;
            SetCameraMode(modes.GetArrayElementAtIndex(0), "CHASE", chase);
            SetCameraMode(modes.GetArrayElementAtIndex(1), "FPV", fpv);
            so.FindProperty("activeIndex").intValue = 0;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(mainCam.gameObject.scene);
            EditorSceneManager.SaveScene(mainCam.gameObject.scene);
            Debug.Log("[CarAndUiBuilder] Camera configured: CHASE <-> FPV (Driver seat: 0.33, 1.28, -0.18)");
        }

        private static void SetCameraMode(SerializedProperty elem, string name, MonoBehaviour rig)
        {
            elem.FindPropertyRelative("displayName").stringValue = name;
            elem.FindPropertyRelative("rigBehaviour").objectReferenceValue = rig;
        }

        private static RouteProgressManager BuildRouteProgress(Transform parent, CarController car)
        {
            var go = new GameObject("RouteProgressManager");
            go.transform.SetParent(parent, false);
            var mgr = go.AddComponent<RouteProgressManager>();
            var so = new SerializedObject(mgr);
            so.FindProperty("car").objectReferenceValue = car;
            so.FindProperty("roadSpline").objectReferenceValue = Object.FindAnyObjectByType<SplineContainer>();
            so.FindProperty("checkpointMarkerPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/CheckpointGate.prefab");
            so.ApplyModifiedPropertiesWithoutUndo();
            return mgr;
        }

        private static void SpawnOncomingTraffic(Transform parent)
        {
            var spline = Object.FindAnyObjectByType<SplineContainer>();
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var player = Object.FindAnyObjectByType<CarController>();
            if (spline == null) return;

            var trafficSystemGo = new GameObject("SingleLaneTrafficSystem");
            trafficSystemGo.transform.SetParent(parent, false);

            var bayRegistry = trafficSystemGo.AddComponent<PassingBayRegistry>();
            bayRegistry.Initialize(spline, terrain);

            var trafficMgr = trafficSystemGo.AddComponent<SingleLaneTrafficManager>();

            string[] prefabPaths =
            {
                "Assets/_Project/Prefabs/Environment/Traffic_WagonR.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_Ambassador.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_Bolero.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_Thar.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_Alto.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_Truck.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_AshokBus.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_AutoRickshaw.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_Duster.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_Wrangler.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_G63.prefab",
                "Assets/_Project/Prefabs/Environment/TrafficPickup.prefab",
                "Assets/_Project/Prefabs/Environment/TrafficBus.prefab",
                "Assets/_Project/Prefabs/Environment/TrafficCar.prefab"
            };

            var loadedPrefabs = new List<GameObject>();
            foreach (var p in prefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (prefab != null) loadedPrefabs.Add(prefab);
            }

            var hornClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Horn_Pahadi.wav");
            trafficMgr.Initialize(spline, bayRegistry, player, loadedPrefabs.ToArray(), hornClip);
        }

        private static WeatherAndAtmosphereController BuildWeatherController(Transform parent, CarController car, CarLightsController lights)
        {
            var go = new GameObject("WeatherController");
            go.transform.SetParent(parent, false);

            ParticleSystem rainPs = SpawnWeatherVfx("Assets/VFX/VFX_Rain.prefab", "Weather_RainVFX", go.transform);
            ParticleSystem snowPs = SpawnWeatherVfx("Assets/VFX/VFX_Snow.prefab", "Weather_SnowVFX", go.transform);

            Light dirLight = null;
            foreach (var l in Object.FindObjectsByType<Light>())
            {
                if (l.type == LightType.Directional) { dirLight = l; break; }
            }

            var ctrl = go.AddComponent<WeatherAndAtmosphereController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("directionalLight").objectReferenceValue = dirLight;
            so.FindProperty("daySkybox").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkyDay.mat");
            so.FindProperty("sunsetSkybox").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkySunset.mat");
            so.FindProperty("rainParticles").objectReferenceValue = rainPs;
            so.FindProperty("snowParticles").objectReferenceValue = snowPs;
            so.FindProperty("car").objectReferenceValue = car;
            so.FindProperty("carLights").objectReferenceValue = lights;
            so.ApplyModifiedPropertiesWithoutUndo();
            return ctrl;
        }

        private static ParticleSystem SpawnWeatherVfx(string prefabPath, string name, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return null;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.SetActive(false);
            return inst.GetComponentInChildren<ParticleSystem>(true);
        }

        private static Material ClassifyTharBodyMaterial(MeshRenderer mr, Material bodyMat, Material trimMat, Material glassMat, Material rimMat)
        {
            string n = mr.gameObject.name;
            Bounds b = mr.bounds;

            if (n.Contains("pPlane") || n.Contains("polySurface810") || n.Contains("polySurface815"))
                return glassMat;

            if (n.Contains("pCylinder") || n.Contains("polySurface285") || n.Contains("polySurface355"))
                return rimMat;

            if (b.center.y < 0.55f || b.center.y > 1.45f || n.Contains("pCube") || n.Contains("polySurface350") || n.Contains("polySurface262") || n.Contains("polySurface335"))
                return trimMat;

            return bodyMat;
        }

        internal static Transform BuildWheelPivot(string name, Transform parent, List<Transform> parts, out Vector3 center, out float radius)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);

            if (parts.Count == 0)
            {
                center = Vector3.zero;
                radius = 0.42f;
                return pivot.transform;
            }

            Bounds combined = parts[0].GetComponent<Renderer>().bounds;
            for (int i = 1; i < parts.Count; i++)
                combined.Encapsulate(parts[i].GetComponent<Renderer>().bounds);

            center = combined.center;
            radius = combined.extents.y;
            pivot.transform.position = center;

            foreach (var p in parts)
                p.SetParent(pivot.transform, true);

            return pivot.transform;
        }

        internal static WheelCollider CreateWheelCollider(string name, Transform parent, Vector3 pos, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos + Vector3.up * 0.08f;
            var wc = go.AddComponent<WheelCollider>();
            wc.mass = 28f;
            wc.radius = radius;
            wc.wheelDampingRate = 0.35f;
            wc.suspensionDistance = 0.24f;
            return wc;
        }

        internal static void SetAxle(SerializedObject so, string propName, WheelCollider wc, Transform vis, bool isFront)
        {
            var p = so.FindProperty(propName);
            p.FindPropertyRelative("collider").objectReferenceValue = wc;
            p.FindPropertyRelative("visualTransform").objectReferenceValue = vis;
            p.FindPropertyRelative("isFront").boolValue = isFront;
        }

        internal static void SetupCarEffects(GameObject root, Vector3 posRL, Vector3 posRR)
        {
            var effects = root.AddComponent<CarEffectsController>();

            AudioSource engineSrc = CreateAudioSource(root, "Audio_Engine", "Assets/_Project/Audio/Engine_Loop_Placeholder.wav", true, true, 0.50f);
            AudioSource skidSrc = CreateAudioSource(root, "Audio_Skid", "Assets/_Project/Audio/Tire_Skid_Placeholder.wav", true, false, 0f);
            AudioSource dirtSrc = CreateAudioSource(root, "Audio_Dirt", "Assets/_Project/Audio/Dirt_Gravel_Placeholder.wav", true, false, 0f);
            AudioSource hornSrc = CreateAudioSource(root, "Audio_Horn", "Assets/_Project/Audio/Horn_Pahadi.wav", false, false, 0.65f);
            AudioSource impactSrc = CreateAudioSource(root, "Audio_Impact", "Assets/_Project/Audio/Impact_Thud.wav", false, false, 0.70f);

            ParticleSystem smokePs = CreateParticleSystem(root, "FX_TireSmoke", (posRL + posRR) * 0.5f, new Color(0.85f, 0.85f, 0.85f, 0.35f), 0.55f);
            ParticleSystem dustPs = CreateParticleSystem(root, "FX_DirtDust", (posRL + posRR) * 0.5f, new Color(0.58f, 0.46f, 0.34f, 0.45f), 0.80f);

            var so = new SerializedObject(effects);
            so.FindProperty("engineAudio").objectReferenceValue = engineSrc;
            so.FindProperty("skidAudio").objectReferenceValue = skidSrc;
            so.FindProperty("dirtAudio").objectReferenceValue = dirtSrc;
            so.FindProperty("hornAudio").objectReferenceValue = hornSrc;
            so.FindProperty("impactAudio").objectReferenceValue = impactSrc;
            so.FindProperty("tireSmokeParticles").objectReferenceValue = smokePs;
            so.FindProperty("dirtDustParticles").objectReferenceValue = dustPs;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static AudioSource CreateAudioSource(GameObject root, string childName, string clipPath, bool loop, bool playOnAwake, float volume)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(root.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            src.loop = loop;
            src.playOnAwake = playOnAwake;
            src.volume = volume;
            src.spatialBlend = 0.7f;
            return src;
        }

        private static ParticleSystem CreateParticleSystem(GameObject root, string childName, Vector3 localPos, Color color, float startSize)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.startLifetime = 0.9f;
            main.startSpeed = 1.6f;
            main.startSize = startSize;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 32;

            var emission = ps.emission;
            emission.rateOverTime = 24f;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.6f;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                string softTexPath = "Assets/_Project/Textures/Particle_SoftCircle.png";
                if (!System.IO.File.Exists(softTexPath))
                {
                    var pTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                    var px = new Color32[64 * 64];
                    for (int y = 0; y < 64; y++)
                    {
                        for (int x = 0; x < 64; x++)
                        {
                            float dx = (x + 0.5f) / 32f - 1f;
                            float dy = (y + 0.5f) / 32f - 1f;
                            float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                            float a = d * d * (3f - 2f * d);
                            px[y * 64 + x] = new Color(1f, 1f, 1f, a);
                        }
                    }
                    pTex.SetPixels32(px);
                    pTex.Apply();
                    System.IO.File.WriteAllBytes(softTexPath, pTex.EncodeToPNG());
                    Object.DestroyImmediate(pTex);
                    AssetDatabase.ImportAsset(softTexPath);
                }

                Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                Material pMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_UrpParticle.mat");
                if (pMat == null && particleShader != null)
                {
                    pMat = new Material(particleShader);
                    if (pMat.HasProperty("_Surface")) pMat.SetFloat("_Surface", 1f);
                    if (pMat.HasProperty("_Blend")) pMat.SetFloat("_Blend", 0f);
                    pMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    pMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    pMat.SetInt("_ZWrite", 0);
                    pMat.renderQueue = 3000;
                    AssetDatabase.CreateAsset(pMat, "Assets/_Project/Materials/Mat_UrpParticle.mat");
                }
                if (pMat != null)
                {
                    Texture2D softTex = AssetDatabase.LoadAssetAtPath<Texture2D>(softTexPath);
                    if (softTex != null && pMat.HasProperty("_BaseMap")) pMat.SetTexture("_BaseMap", softTex);
                    EditorUtility.SetDirty(pMat);
                    pr.sharedMaterial = pMat;
                }
            }

            return ps;
        }

        private static void CreatePrimitiveBodyPlaceholder(Transform parent, Material bodyMat, Material trimMat)
        {
            var chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chassis.name = "Placeholder_Chassis";
            chassis.transform.SetParent(parent, false);
            chassis.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            chassis.transform.localScale = new Vector3(1.85f, 0.75f, 3.9f);
            Object.DestroyImmediate(chassis.GetComponent<Collider>());
            chassis.GetComponent<Renderer>().sharedMaterial = bodyMat;

            var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cabin.name = "Placeholder_Cabin";
            cabin.transform.SetParent(parent, false);
            cabin.transform.localPosition = new Vector3(0f, 1.48f, -0.35f);
            cabin.transform.localScale = new Vector3(1.68f, 0.65f, 2.0f);
            Object.DestroyImmediate(cabin.GetComponent<Collider>());
            cabin.GetComponent<Renderer>().sharedMaterial = trimMat;
        }

        private static Transform CreatePrimitiveWheel(string name, Transform parent, Vector3 pos, float radius, Material mat)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = pos;

            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "WheelMesh";
            cyl.transform.SetParent(pivot.transform, false);
            cyl.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            cyl.transform.localScale = new Vector3(radius * 2f, 0.16f, radius * 2f);
            Object.DestroyImmediate(cyl.GetComponent<Collider>());
            cyl.GetComponent<Renderer>().sharedMaterial = mat;
            return pivot.transform;
        }

        private static void BuildTouchUiAndInput(
            CarController carController,
            SurfaceDetector surfaceDetector,
            WaterWadingHandler waterWading,
            FuelSystem fuelSystem,
            CarLightsController carLights,
            CarEffectsController carEffects,
            CameraManager cameraManager,
            WeatherAndAtmosphereController weatherController,
            RouteProgressManager routeProgress)
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif

            var canvasGo = new GameObject("HillDriveCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var safeRoot = CreateUiRect("SafeAreaRoot", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Full-screen touch orbit zone behind HUD controls (swiping screen freely orbits chase camera around vehicle)
            var touchOrbitRect = CreateUiRect("TouchOrbitZone", safeRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var touchOrbitImg = touchOrbitRect.gameObject.AddComponent<Image>();
            touchOrbitImg.color = new Color(0f, 0f, 0f, 0f);
            touchOrbitImg.raycastTarget = true;
            var orbitZone = touchOrbitRect.gameObject.AddComponent<TouchOrbitZone>();
            var chaseCam = cameraManager != null ? cameraManager.GetComponent<ChaseCameraController>() : Object.FindAnyObjectByType<ChaseCameraController>();
            var orbitSo = new SerializedObject(orbitZone);
            orbitSo.FindProperty("chaseCamera").objectReferenceValue = chaseCam;
            orbitSo.ApplyModifiedPropertiesWithoutUndo();

            // STEERING SIDE ROOT (Default on Right: anchor (1, 0), pivot (0.5, 0.5), pos (-260, 240), size (480, 480))
            var steerSideRoot = CreateUiRect("SteeringSideRoot", safeRoot, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-260f, 240f), new Vector2(480f, 480f));
            steerSideRoot.pivot = new Vector2(0.5f, 0.5f);

            // Steering Wheel: 415 x 415 px (larger for comfortable thumb/finger grip on mobile)
            Sprite wheelSprite = EnsureSpriteImport("Assets/_Project/UI/SteeringWheel.png");
            var steerArea = CreateUiRect("SteeringControl", steerSideRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(415f, 415f));
            var wheelImg = steerArea.gameObject.AddComponent<Image>();
            wheelImg.sprite = wheelSprite;
            wheelImg.preserveAspect = true;
            var steeringWheel = steerArea.gameObject.AddComponent<TouchSteeringWheel>();
            var swSo = new SerializedObject(steeringWheel);
            swSo.FindProperty("wheelGraphic").objectReferenceValue = steerArea;
            swSo.ApplyModifiedPropertiesWithoutUndo();

            // Arrow Buttons Root (for Button Steering mode)
            var arrowSteerArea = CreateUiRect("ArrowSteeringControl", steerSideRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380f, 170f));
            var leftBtnRect = CreateUiRect("LeftSteerButton", arrowSteerArea, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(85f, 0f), new Vector2(155f, 145f));
            leftBtnRect.gameObject.AddComponent<Image>().color = new Color(0.18f, 0.28f, 0.42f, 0.82f);
            var leftSteerBtn = leftBtnRect.gameObject.AddComponent<HoldButton>();
            CreateTmpLabel("Label", leftBtnRect, "< LEFT", 28, Color.white);

            var rightBtnRect = CreateUiRect("RightSteerButton", arrowSteerArea, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-85f, 0f), new Vector2(155f, 145f));
            rightBtnRect.gameObject.AddComponent<Image>().color = new Color(0.18f, 0.28f, 0.42f, 0.82f);
            var rightSteerBtn = rightBtnRect.gameObject.AddComponent<HoldButton>();
            CreateTmpLabel("Label", rightBtnRect, "RIGHT >", 28, Color.white);
            arrowSteerArea.gameObject.SetActive(false);

            // Horn Button (positioned near the steering wheel)
            var hornRect = CreateUiRect("HornButton", steerSideRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-205f, -115f), new Vector2(115f, 92f));
            hornRect.gameObject.AddComponent<Image>().color = new Color(0.90f, 0.65f, 0.12f, 0.80f);
            var hornBtn = hornRect.gameObject.AddComponent<HoldButton>();
            CreateTmpLabel("Label", hornRect, "HORN", 24, Color.white);

            // PEDALS SIDE ROOT (Default on Left: anchor (0, 0), pivot (0.5, 0.5), pos (260, 240), size (480, 480))
            var pedalsSideRoot = CreateUiRect("PedalsSideRoot", safeRoot, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(260f, 240f), new Vector2(480f, 480f));
            pedalsSideRoot.pivot = new Vector2(0.5f, 0.5f);

            // Gas Pedal: Largest pedal (210 x 290 px)
            var gasRect = CreateUiRect("GasButton", pedalsSideRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110f, -20f), new Vector2(210f, 290f));
            gasRect.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.65f, 0.28f, 0.85f);
            var gasBtn = gasRect.gameObject.AddComponent<HoldButton>();
            CreateTmpLabel("Label", gasRect, "GAS", 36, Color.white);

            // Brake Pedal: Slightly smaller (175 x 210 px), acts as regular and holding brake
            var brakeRect = CreateUiRect("BrakeButton", pedalsSideRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-110f, -60f), new Vector2(175f, 210f));
            brakeRect.gameObject.AddComponent<Image>().color = new Color(0.78f, 0.18f, 0.18f, 0.82f);
            var brakeBtn = brakeRect.gameObject.AddComponent<HoldButton>();
            CreateTmpLabel("Label", brakeRect, "BRAKE", 30, Color.white);

            // Dedicated Reverse Button (R): (120 x 100 px), placed directly above Brake
            var reverseRect = CreateUiRect("ReverseButton", pedalsSideRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-110f, 125f), new Vector2(120f, 100f));
            reverseRect.gameObject.AddComponent<Image>().color = new Color(0.88f, 0.45f, 0.12f, 0.85f);
            var reverseBtn = reverseRect.gameObject.AddComponent<HoldButton>();
            CreateTmpLabel("Label", reverseRect, "R", 38, Color.white);

            // Drivetrain 3-state badge/lever: (210 x 65 px), placed directly above Gas pedal near the pedals
            var (mode4WdBtn, mode4WdLabel) = CreatePillButtonWithAnchors("Mode4WdButton", pedalsSideRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110f, 175f), new Vector2(210f, 65f), "4H (AWD)", new Color(0.98f, 0.82f, 0.28f));

            // CLEAN TOP-LEFT BAR: only MENU, RESET, CAM
            var (menuBtn, _) = CreatePillButton("MenuButton", safeRoot, new Vector2(105f, -58f), new Vector2(145f, 60f), "MENU", new Color(0.96f, 0.84f, 0.30f));
            var (resetBtn, _) = CreatePillButton("ResetButton", safeRoot, new Vector2(262f, -58f), new Vector2(145f, 60f), "RESET", Color.white);
            var (camBtn, camLabel) = CreatePillButton("CameraButton", safeRoot, new Vector2(432f, -58f), new Vector2(170f, 60f), "CAM: CHASE", Color.white);

            // TOP-CENTER: Progress & Climb Timer + Inclinometer + Curve Warning Badge
            var progRect = CreateUiRect("ProgressPanel", safeRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(280f, 48f));
            progRect.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.12f, 0.72f);
            var progressTmp = CreateTmpLabel("ProgressText", progRect, "0%  |  00:00", 24, Color.white);

            var inclinoRect = CreateUiRect("InclinometerPanel", safeRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(370f, 34f));
            inclinoRect.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.08f, 0.10f, 0.72f);
            var inclinoTmp = CreateTmpLabel("InclinometerText", inclinoRect, "ALT 1850m  |  SLOPE +12°  |  ROLL 2°", 17, new Color(0.85f, 0.92f, 1f));

            var curveWarningRect = CreateUiRect("CurveWarningPanel", safeRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(430f, 48f));
            curveWarningRect.gameObject.AddComponent<Image>().color = new Color(0.18f, 0.05f, 0.05f, 0.88f);
            var curveWarningTmp = CreateTmpLabel("CurveWarningText", curveWarningRect, "! 50m: HAIRPIN >>>", 24, new Color(1f, 0.82f, 0.18f));
            curveWarningRect.gameObject.SetActive(false);

            // Phase 3: Cliff-Edge Warning Panel & Edge Border Danger Vignette
            var cliffWarningRect = CreateUiRect("CliffWarningPanel", safeRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(560f, 50f));
            cliffWarningRect.gameObject.AddComponent<Image>().color = new Color(0.18f, 0.04f, 0.04f, 0.92f);
            var cliffWarningTmp = CreateTmpLabel("CliffWarningText", cliffWarningRect, "⚠️ CAUTION: CLIFF EDGE!", 22, new Color(1f, 0.74f, 0.12f));
            cliffWarningRect.gameObject.SetActive(false);

            // Phase 6: River Crossing & Water Wading Panel
            var waterWadingRect = CreateUiRect("WaterWadingPanel", safeRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -192f), new Vector2(560f, 44f));
            waterWadingRect.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.16f, 0.22f, 0.92f);
            var waterWadingTmp = CreateTmpLabel("WaterWadingText", waterWadingRect, "RIVER WADING: 0.25m / 0.60m  |  USE 4L", 21, new Color(0.35f, 0.85f, 1f));
            waterWadingRect.gameObject.SetActive(false);

            var vignetteRect = CreateUiRect("CliffEdgeVignette", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var vignetteImg = vignetteRect.gameObject.AddComponent<Image>();
            vignetteImg.color = new Color(0.95f, 0.15f, 0.15f, 0f);
            vignetteImg.raycastTarget = false;
            vignetteRect.gameObject.SetActive(false);

            // Phase 3: Full-Screen Fade Transition Overlay for Safe Fall Respawn
            var fadeRect = CreateUiRect("ScreenFadeOverlay", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fadeImg = fadeRect.gameObject.AddComponent<Image>();
            fadeImg.color = Color.black;
            fadeImg.raycastTarget = false;
            var fadeCg = fadeRect.gameObject.AddComponent<CanvasGroup>();
            fadeCg.alpha = 0f;
            fadeCg.blocksRaycasts = false;

            // Wire CliffEdgeHudUI
            var cliffHud = canvasGo.AddComponent<CliffEdgeHudUI>();
            var chSo = new SerializedObject(cliffHud);
            chSo.FindProperty("surfaceDetector").objectReferenceValue = surfaceDetector;
            chSo.FindProperty("screenFadeCanvasGroup").objectReferenceValue = fadeCg;
            chSo.FindProperty("warningPanelRoot").objectReferenceValue = cliffWarningRect.gameObject;
            chSo.FindProperty("warningText").objectReferenceValue = cliffWarningTmp;
            chSo.FindProperty("warningBorderVignette").objectReferenceValue = vignetteImg;
            chSo.ApplyModifiedPropertiesWithoutUndo();

            var bannerRect = CreateUiRect("CheckpointBanner", safeRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -195f), new Vector2(560f, 54f));
            var bannerTmp = CreateTmpLabel("BannerText", bannerRect, "", 30, new Color(1f, 0.86f, 0.24f));

            // TOP-RIGHT: Speedometer + Gear
            var hudRect = CreateUiRect("SpeedGearPanel", safeRoot, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-155f, -74f), new Vector2(250f, 102f));
            hudRect.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.12f, 0.72f);

            var speedRect = CreateUiRect("SpeedText", hudRect, new Vector2(0f, 0f), new Vector2(0.65f, 1f), Vector2.zero, new Vector2(-10f, -10f));
            var speedTmp = CreateTmpLabel("Value", speedRect, "0", 52, Color.white);
            speedTmp.alignment = TextAlignmentOptions.Right;

            var unitRect = CreateUiRect("UnitText", hudRect, new Vector2(0f, 0f), new Vector2(0.65f, 0.3f), Vector2.zero, Vector2.zero);
            var unitTmp = CreateTmpLabel("Unit", unitRect, "KM/H", 16, new Color(0.75f, 0.78f, 0.82f));
            unitTmp.alignment = TextAlignmentOptions.Right;

            var gearRect = CreateUiRect("GearText", hudRect, new Vector2(0.65f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            var gearTmp = CreateTmpLabel("Gear", gearRect, "N", 44, new Color(0.98f, 0.76f, 0.22f));

            // Compact Fuel Bar right under Speed/Gear HUD
            var fuelBgRect = CreateUiRect("FuelPanel", safeRoot, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-155f, -142f), new Vector2(250f, 26f));
            fuelBgRect.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.12f, 0.75f);
            var fuelFillRect = CreateUiRect("FuelFill", fuelBgRect, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-4f, -4f));
            var fuelFillImg = fuelFillRect.gameObject.AddComponent<Image>();
            fuelFillImg.color = new Color(0.95f, 0.62f, 0.14f, 0.90f);
            fuelFillImg.type = Image.Type.Filled;
            fuelFillImg.fillMethod = Image.FillMethod.Horizontal;
            var fuelTmp = CreateTmpLabel("FuelText", fuelBgRect, "FUEL 100%", 15, Color.white);

            // Phase 4: Tachometer / RPM Bar right under Fuel Bar
            var rpmBgRect = CreateUiRect("RpmPanel", safeRoot, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-155f, -172f), new Vector2(250f, 26f));
            rpmBgRect.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.12f, 0.75f);
            var rpmFillRect = CreateUiRect("RpmFill", rpmBgRect, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-4f, -4f));
            var rpmFillImg = rpmFillRect.gameObject.AddComponent<Image>();
            rpmFillImg.color = new Color(0.22f, 0.85f, 0.44f, 0.95f);
            rpmFillImg.type = Image.Type.Filled;
            rpmFillImg.fillMethod = Image.FillMethod.Horizontal;
            var rpmTmp = CreateTmpLabel("RpmText", rpmBgRect, "900 RPM", 15, Color.white);

            // Phase 4: Diff-Lock & HDC Touch Buttons right under RPM Bar in Top-Right
            var (diffLockBtn, diffLockLabel) = CreateTopRightPillButton("DiffLockButton", safeRoot, new Vector2(-175f, -214f), new Vector2(95f, 40f), "DIFF: OPEN", Color.white);
            var (hdcBtn, hdcLabel) = CreateTopRightPillButton("HdcButton", safeRoot, new Vector2(-75f, -214f), new Vector2(95f, 40f), "HDC: OFF", Color.white);

            // COLLAPSIBLE SETTINGS DRAWER (top-left dropdown panel, pauses simulation while open)
            var drawerRect = CreateUiRect("SettingsDrawer", safeRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(255f, -425f), new Vector2(440f, 655f));
            drawerRect.gameObject.AddComponent<Image>().color = new Color(0.07f, 0.09f, 0.12f, 0.94f);

            var (modeBtn, modeLabel) = CreateDrawerButton("SteerModeButton", drawerRect, new Vector2(0f, 280f), "STEER: WHEEL", new Color(0.95f, 0.82f, 0.30f));
            var (sideBtn, sideLabel) = CreateDrawerButton("SteerSideButton", drawerRect, new Vector2(0f, 220f), "STEERING: RIGHT", new Color(0.95f, 0.82f, 0.30f));
            var (sensLabel, sensSlider) = CreateDrawerSlider("SensitivitySlider", drawerRect, new Vector2(0f, 155f));
            var (lowRangeBtn, lowRangeLabel) = CreateDrawerButton("LowRangeButton", drawerRect, new Vector2(0f, 90f), "4x4 MODE: 4H (HIGH)", new Color(0.98f, 0.74f, 0.22f));
            var (lightsBtn, lightsLabel) = CreateDrawerButton("LightsButton", drawerRect, new Vector2(0f, 30f), "LIGHTS: OFF", new Color(0.85f, 0.94f, 1f));
            var (weatherBtn, weatherLabel) = CreateDrawerButton("WeatherButton", drawerRect, new Vector2(0f, -30f), "WEATHER: MIST", new Color(0.78f, 0.90f, 1f));
            var (audioBtn, audioLabel) = CreateDrawerButton("AudioButton", drawerRect, new Vector2(0f, -90f), "AUDIO: ON", new Color(0.98f, 0.84f, 0.56f));
            var (mapBtn, mapLabel) = CreateDrawerButton("MapButton", drawerRect, new Vector2(0f, -150f), "SWITCH MAP: NAINITAL", new Color(0.70f, 0.98f, 0.78f));
            var (mainMenuBtn, _) = CreateDrawerButton("MainMenuButton", drawerRect, new Vector2(0f, -210f), "MAIN MENU / GARAGE", new Color(0.95f, 0.88f, 0.72f));
            var (closeBtn, _) = CreateDrawerButton("ResumeButton", drawerRect, new Vector2(0f, -270f), "RESUME", Color.white);
            drawerRect.gameObject.SetActive(false);

            // SUMMIT COMPLETE MODAL
            var summitRect = CreateUiRect("SummitModal", safeRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 440f));
            summitRect.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.13f, 0.95f);
            var sTitleR = CreateUiRect("Title", summitRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(660f, 68f));
            CreateTmpLabel("Text", sTitleR, "SUMMIT REACHED!", 42, new Color(0.98f, 0.80f, 0.24f));
            var sSummaryR = CreateUiRect("Summary", summitRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 25f), new Vector2(640f, 120f));
            var summitSummaryTmp = CreateTmpLabel("Text", sSummaryR, "CLIMB TIME: 00:00", 28, Color.white);
            var (sReplayBtn, _) = CreateDrawerButton("ReplayBtn", summitRect, new Vector2(-175f, -110f), "REPLAY", new Color(0.75f, 0.96f, 0.80f));
            sReplayBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 64f);
            var (sNextBtn, _) = CreateDrawerButton("NextMapBtn", summitRect, new Vector2(55f, -110f), "NEXT MAP", new Color(0.68f, 0.88f, 1f));
            sNextBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 64f);
            var (sMenuBtn, _) = CreateDrawerButton("GarageBtn", summitRect, new Vector2(255f, -110f), "GARAGE", new Color(0.98f, 0.84f, 0.45f));
            sMenuBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(160f, 64f);
            summitRect.gameObject.SetActive(false);

            // Wire CarInputProvider
            var inputGo = new GameObject("CarInputController");
            var inputProvider = inputGo.AddComponent<CarInputProvider>();
            var hudCtrl = canvasGo.AddComponent<DriveHudController>();

            var inpSo = new SerializedObject(inputProvider);
            inpSo.FindProperty("targetCar").objectReferenceValue = carController;
            inpSo.FindProperty("carLights").objectReferenceValue = carLights;
            inpSo.FindProperty("carEffects").objectReferenceValue = carEffects;
            inpSo.FindProperty("cameraManager").objectReferenceValue = cameraManager;
            inpSo.FindProperty("weatherController").objectReferenceValue = weatherController;
            inpSo.FindProperty("routeProgress").objectReferenceValue = routeProgress;
            inpSo.FindProperty("hudController").objectReferenceValue = hudCtrl;
            inpSo.FindProperty("steeringWheel").objectReferenceValue = steeringWheel;
            inpSo.FindProperty("steerLeftButton").objectReferenceValue = leftSteerBtn;
            inpSo.FindProperty("steerRightButton").objectReferenceValue = rightSteerBtn;
            inpSo.FindProperty("arrowButtonsRoot").objectReferenceValue = arrowSteerArea.gameObject;
            inpSo.FindProperty("steeringWheelGraphicRoot").objectReferenceValue = steerArea.gameObject;
            inpSo.FindProperty("gasButton").objectReferenceValue = gasBtn;
            inpSo.FindProperty("brakeButton").objectReferenceValue = brakeBtn;
            inpSo.FindProperty("reverseButton").objectReferenceValue = reverseBtn;
            inpSo.FindProperty("hornButton").objectReferenceValue = hornBtn;
            inpSo.FindProperty("steeringSideRoot").objectReferenceValue = steerSideRoot;
            inpSo.FindProperty("pedalsSideRoot").objectReferenceValue = pedalsSideRoot;
            inpSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire DriveHudController
            var hudSo = new SerializedObject(hudCtrl);
            hudSo.FindProperty("car").objectReferenceValue = carController;
            hudSo.FindProperty("fuelSystem").objectReferenceValue = fuelSystem;
            hudSo.FindProperty("carLights").objectReferenceValue = carLights;
            hudSo.FindProperty("inputProvider").objectReferenceValue = inputProvider;
            hudSo.FindProperty("cameraManager").objectReferenceValue = cameraManager;
            hudSo.FindProperty("weatherController").objectReferenceValue = weatherController;
            hudSo.FindProperty("routeProgress").objectReferenceValue = routeProgress;
            hudSo.FindProperty("speedText").objectReferenceValue = speedTmp;
            hudSo.FindProperty("gearText").objectReferenceValue = gearTmp;
            hudSo.FindProperty("progressTimerText").objectReferenceValue = progressTmp;
            hudSo.FindProperty("inclinometerText").objectReferenceValue = inclinoTmp;
            hudSo.FindProperty("curveWarningRoot").objectReferenceValue = curveWarningRect.gameObject;
            hudSo.FindProperty("curveWarningText").objectReferenceValue = curveWarningTmp;
            hudSo.FindProperty("waterWading").objectReferenceValue = waterWading;
            hudSo.FindProperty("waterWadingRoot").objectReferenceValue = waterWadingRect.gameObject;
            hudSo.FindProperty("waterWadingText").objectReferenceValue = waterWadingTmp;
            hudSo.FindProperty("bannerText").objectReferenceValue = bannerTmp;
            hudSo.FindProperty("fuelFillBar").objectReferenceValue = fuelFillImg;
            hudSo.FindProperty("fuelText").objectReferenceValue = fuelTmp;
            hudSo.FindProperty("rpmFillBar").objectReferenceValue = rpmFillImg;
            hudSo.FindProperty("rpmText").objectReferenceValue = rpmTmp;
            hudSo.FindProperty("mode4WdButton").objectReferenceValue = mode4WdBtn;
            hudSo.FindProperty("mode4WdLabel").objectReferenceValue = mode4WdLabel;
            hudSo.FindProperty("diffLockButton").objectReferenceValue = diffLockBtn;
            hudSo.FindProperty("diffLockLabel").objectReferenceValue = diffLockLabel;
            hudSo.FindProperty("hdcButton").objectReferenceValue = hdcBtn;
            hudSo.FindProperty("hdcLabel").objectReferenceValue = hdcLabel;
            hudSo.FindProperty("resetButton").objectReferenceValue = resetBtn;
            hudSo.FindProperty("cameraButton").objectReferenceValue = camBtn;
            hudSo.FindProperty("cameraLabel").objectReferenceValue = camLabel;
            hudSo.FindProperty("menuButton").objectReferenceValue = menuBtn;
            hudSo.FindProperty("settingsDrawerRoot").objectReferenceValue = drawerRect.gameObject;
            hudSo.FindProperty("closeDrawerButton").objectReferenceValue = closeBtn;
            hudSo.FindProperty("steerModeButton").objectReferenceValue = modeBtn;
            hudSo.FindProperty("steerModeLabel").objectReferenceValue = modeLabel;
            hudSo.FindProperty("steerSideButton").objectReferenceValue = sideBtn;
            hudSo.FindProperty("steerSideLabel").objectReferenceValue = sideLabel;
            hudSo.FindProperty("sensitivitySlider").objectReferenceValue = sensSlider;
            hudSo.FindProperty("sensitivityValueLabel").objectReferenceValue = sensLabel;
            hudSo.FindProperty("lowRangeButton").objectReferenceValue = lowRangeBtn;
            hudSo.FindProperty("lowRangeLabel").objectReferenceValue = lowRangeLabel;
            hudSo.FindProperty("lightsButton").objectReferenceValue = lightsBtn;
            hudSo.FindProperty("lightsLabel").objectReferenceValue = lightsLabel;
            hudSo.FindProperty("weatherButton").objectReferenceValue = weatherBtn;
            hudSo.FindProperty("weatherLabel").objectReferenceValue = weatherLabel;
            hudSo.FindProperty("mapButton").objectReferenceValue = mapBtn;
            hudSo.FindProperty("mapLabel").objectReferenceValue = mapLabel;
            hudSo.FindProperty("audioButton").objectReferenceValue = audioBtn;
            hudSo.FindProperty("audioLabel").objectReferenceValue = audioLabel;
            hudSo.FindProperty("mainMenuButton").objectReferenceValue = mainMenuBtn;
            hudSo.FindProperty("steeringWheelGraphicRoot").objectReferenceValue = steerArea.gameObject;
            hudSo.FindProperty("summitModalRoot").objectReferenceValue = summitRect.gameObject;
            hudSo.FindProperty("summitSummaryText").objectReferenceValue = summitSummaryTmp;
            hudSo.FindProperty("summitReplayButton").objectReferenceValue = sReplayBtn;
            hudSo.FindProperty("summitNextMapButton").objectReferenceValue = sNextBtn;
            hudSo.FindProperty("summitMenuButton").objectReferenceValue = sMenuBtn;
            hudSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static (Button button, TextMeshProUGUI label) CreatePillButton(
            string name, Transform parent, Vector2 anchoredPos, Vector2 size, string text, Color labelColor)
        {
            var rect = CreateUiRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), anchoredPos, size);
            rect.gameObject.AddComponent<Image>().color = new Color(0.10f, 0.12f, 0.15f, 0.78f);
            var btn = rect.gameObject.AddComponent<Button>();
            var tmp = CreateTmpLabel("Label", rect, text, 22, labelColor);
            return (btn, tmp);
        }

        private static (Button button, TextMeshProUGUI label) CreatePillButtonWithAnchors(
            string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, string text, Color labelColor)
        {
            var rect = CreateUiRect(name, parent, anchorMin, anchorMax, anchoredPos, size);
            rect.gameObject.AddComponent<Image>().color = new Color(0.10f, 0.12f, 0.15f, 0.85f);
            var btn = rect.gameObject.AddComponent<Button>();
            var tmp = CreateTmpLabel("Label", rect, text, 22, labelColor);
            return (btn, tmp);
        }

        private static (Button button, TextMeshProUGUI label) CreateTopRightPillButton(
            string name, Transform parent, Vector2 anchoredPos, Vector2 size, string text, Color labelColor)
        {
            var rect = CreateUiRect(name, parent, new Vector2(1f, 1f), new Vector2(1f, 1f), anchoredPos, size);
            rect.gameObject.AddComponent<Image>().color = new Color(0.10f, 0.12f, 0.15f, 0.85f);
            var btn = rect.gameObject.AddComponent<Button>();
            var tmp = CreateTmpLabel("Label", rect, text, 14, labelColor);
            return (btn, tmp);
        }

        private static (Button button, TextMeshProUGUI label) CreateDrawerButton(
            string name, Transform parent, Vector2 anchoredPos, string text, Color labelColor)
        {
            var rect = CreateUiRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(380f, 56f));
            rect.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.19f, 0.24f, 0.95f);
            var btn = rect.gameObject.AddComponent<Button>();
            var tmp = CreateTmpLabel("Label", rect, text, 23, labelColor);
            return (btn, tmp);
        }

        private static (TextMeshProUGUI label, Slider slider) CreateDrawerSlider(string name, Transform parent, Vector2 anchoredPos)
        {
            var container = CreateUiRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(380f, 68f));
            var labelRect = CreateUiRect("Label", container, new Vector2(0f, 0.5f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            var label = CreateTmpLabel("Text", labelRect, "STEER SENS: 1.0x", 20, Color.white);

            var sliderGo = new GameObject("Slider", typeof(RectTransform));
            var srt = sliderGo.GetComponent<RectTransform>();
            srt.SetParent(container, false);
            srt.anchorMin = new Vector2(0.05f, 0.08f);
            srt.anchorMax = new Vector2(0.95f, 0.48f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            var bg = CreateUiRect("Background", srt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.gameObject.AddComponent<Image>().color = new Color(0.22f, 0.25f, 0.30f, 1f);

            var fillArea = CreateUiRect("Fill Area", srt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fill = CreateUiRect("Fill", fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.gameObject.AddComponent<Image>().color = new Color(0.95f, 0.72f, 0.18f, 1f);

            var handleArea = CreateUiRect("Handle Slide Area", srt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = CreateUiRect("Handle", handleArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 34f));
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = Color.white;

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            return (label, slider);
        }

        private static Sprite EnsureSpriteImport(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static RectTransform CreateUiRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        private static TextMeshProUGUI CreateTmpLabel(string name, Transform parent, string text, float fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void DestroyExistingByName(string name)
        {
            var existing = GameObject.Find(name);
            if (existing != null) Object.DestroyImmediate(existing);
        }
    }
}
