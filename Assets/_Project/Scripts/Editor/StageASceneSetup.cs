#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using HillDrive.Vehicle;
using HillDrive.UI;
using HillDrive.Core;

namespace HillDrive.Editor
{
    public static class StageASceneSetup
    {
        [MenuItem("HillDrive/Setup Stage A Systems In Scene")]
        public static void SetupScene()
        {
            var car = Object.FindAnyObjectByType<CarController>();
            if (car == null)
            {
                Debug.LogWarning("[StageASceneSetup] No CarController found in active scene!");
                return;
            }

            // 1. Ensure Vehicle Systems on Car
            var thermal = car.GetComponent<VehicleThermalSystem>();
            if (thermal == null) thermal = car.gameObject.AddComponent<VehicleThermalSystem>();

            var chock = car.GetComponent<HillStartAndChockSystem>();
            if (chock == null) chock = car.gameObject.AddComponent<HillStartAndChockSystem>();

            var tyres = car.GetComponent<TyreAndSurfaceSystem>();
            if (tyres == null) tyres = car.gameObject.AddComponent<TyreAndSurfaceSystem>();

            // 2. Load and bind CarSpec
            string specName = car.gameObject.name.Contains("Bolero") ? "CarSpec_Bolero" :
                             (car.gameObject.name.Contains("Alto") ? "CarSpec_Alto" : "CarSpec_Thar");
            var specAsset = AssetDatabase.LoadAssetAtPath<CarSpecSO>($"Assets/_Project/Data/CarSpecs/{specName}.asset");
            if (specAsset != null)
            {
                car.ApplyCarSpec(specAsset);
                thermal.BindSpec(specAsset);
                chock.BindSpec(specAsset);
                tyres.BindSpec(specAsset);
                EditorUtility.SetDirty(car);
            }

            // 3. Ensure DebugPanel in Scene
            var debugGo = GameObject.Find("DebugManager");
            if (debugGo == null)
            {
                debugGo = new GameObject("DebugManager");
                Undo.RegisterCreatedObjectUndo(debugGo, "Create DebugManager");
            }
            var debugPanel = debugGo.GetComponent<DebugPanel>();
            if (debugPanel == null) debugPanel = debugGo.AddComponent<DebugPanel>();
            debugPanel.BindCar(car);

            // 4. Setup HUD Thermal Readout & Vehicle Setup Panel
            var canvas = GameObject.Find("HillDriveCanvas");
            if (canvas != null)
            {
                var hud = canvas.GetComponentInChildren<DriveHudController>(true);
                var safeArea = canvas.transform.Find("SafeAreaRoot");
                if (safeArea != null)
                {
                    EnsureVehicleSetupModal(safeArea, hud, car, tyres, chock);
                    EnsureThermalHudBar(safeArea, hud, thermal);
                }
            }

            EditorUtility.SetDirty(car.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(car.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            Debug.Log("[StageASceneSetup] Stage A Vehicle Systems configured and saved!");
        }

        private static void EnsureThermalHudBar(Transform safeArea, DriveHudController hud, VehicleThermalSystem thermal)
        {
            var telemetryRoot = safeArea.Find("TelemetryRoot");
            if (telemetryRoot == null) telemetryRoot = safeArea;

            var existingText = telemetryRoot.Find("ThermalReadoutText");
            TextMeshProUGUI tmp = null;
            if (existingText == null)
            {
                var go = new GameObject("ThermalReadoutText");
                go.transform.SetParent(telemetryRoot, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -68f);
                rt.sizeDelta = new Vector2(480f, 24f);

                tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontSize = 13f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = new Color(0.9f, 0.9f, 0.9f, 0.85f);
                tmp.text = "DISC 50°C | COOLANT 90°C";
            }
            else
            {
                tmp = existingText.GetComponent<TextMeshProUGUI>();
            }

            if (hud != null)
            {
                var so = new SerializedObject(hud);
                var prop = so.FindProperty("thermalReadoutText");
                if (prop != null)
                {
                    prop.objectReferenceValue = tmp;
                    so.ApplyModifiedProperties();
                }
            }
        }

        private static void EnsureVehicleSetupModal(Transform safeArea, DriveHudController hud, CarController car, TyreAndSurfaceSystem tyres, HillStartAndChockSystem chock)
        {
            var existingModal = safeArea.Find("VehicleSetupModal");
            if (existingModal != null)
            {
                var existingSetup = existingModal.GetComponent<VehicleSetupPanel>();
                if (existingSetup != null) existingSetup.BindCar(car);
                return;
            }

            // Create Modal Window
            var modalGo = new GameObject("VehicleSetupModal");
            modalGo.transform.SetParent(safeArea, false);
            var modalRt = modalGo.AddComponent<RectTransform>();
            modalRt.anchorMin = new Vector2(0.5f, 0.5f);
            modalRt.anchorMax = new Vector2(0.5f, 0.5f);
            modalRt.pivot = new Vector2(0.5f, 0.5f);
            modalRt.sizeDelta = new Vector2(440f, 320f);

            var bgImg = modalGo.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.10f, 0.14f, 0.96f);

            var outline = modalGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.95f, 0.65f, 0.12f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);

            var setupPanel = modalGo.AddComponent<VehicleSetupPanel>();

            // Title
            var titleGo = new GameObject("Title");
            titleGo.transform.SetParent(modalGo.transform, false);
            var titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -12f);
            titleRt.sizeDelta = new Vector2(0f, 32f);
            var titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "VEHICLE SETUP (गाड़ी सेटअप)";
            titleTmp.fontSize = 18f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(0.95f, 0.75f, 0.15f);

            // Close Button
            var closeGo = new GameObject("CloseButton");
            closeGo.transform.SetParent(modalGo.transform, false);
            var closeRt = closeGo.AddComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(0.5f, 0f);
            closeRt.anchorMax = new Vector2(0.5f, 0f);
            closeRt.pivot = new Vector2(0.5f, 0f);
            closeRt.anchoredPosition = new Vector2(0f, 12f);
            closeRt.sizeDelta = new Vector2(180f, 36f);
            var closeImg = closeGo.AddComponent<Image>();
            closeImg.color = new Color(0.18f, 0.65f, 0.32f);
            var closeBtn = closeGo.AddComponent<Button>();

            var closeLblGo = new GameObject("Label");
            closeLblGo.transform.SetParent(closeGo.transform, false);
            var closeLblRt = closeLblGo.AddComponent<RectTransform>();
            closeLblRt.anchorMin = Vector2.zero;
            closeLblRt.anchorMax = Vector2.one;
            closeLblRt.sizeDelta = Vector2.zero;
            var closeLblTmp = closeLblGo.AddComponent<TextMeshProUGUI>();
            closeLblTmp.text = "APPLY / CLOSE";
            closeLblTmp.fontSize = 14f;
            closeLblTmp.fontStyle = FontStyles.Bold;
            closeLblTmp.alignment = TextAlignmentOptions.Center;
            closeLblTmp.color = Color.white;

            // Wire serialized fields on VehicleSetupPanel
            var so = new SerializedObject(setupPanel);
            so.FindProperty("panelRoot").objectReferenceValue = modalGo;
            so.FindProperty("titleText").objectReferenceValue = titleTmp;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.ApplyModifiedProperties();

            // Setup button in SettingsDrawer
            var drawer = safeArea.Find("SettingsDrawer");
            if (drawer != null)
            {
                var resumeBtn = drawer.Find("ResumeButton");
                if (resumeBtn != null)
                {
                    var setupBtnGo = Object.Instantiate(resumeBtn.gameObject, drawer);
                    setupBtnGo.name = "VehicleSetupButton";
                    setupBtnGo.transform.SetSiblingIndex(resumeBtn.GetSiblingIndex());
                    var btnComp = setupBtnGo.GetComponent<Button>();
                    var lblComp = setupBtnGo.GetComponentInChildren<TextMeshProUGUI>();
                    if (lblComp != null) lblComp.text = "VEHICLE SETUP (टायर / चेन)";
                    if (btnComp != null)
                    {
                        btnComp.onClick = new Button.ButtonClickedEvent();
                        btnComp.onClick.AddListener(setupPanel.OpenPanel);
                    }
                }
            }

            modalGo.SetActive(false);
            setupPanel.BindCar(car);
        }
    }
}
#endif
