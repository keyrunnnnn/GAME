using System.Collections.Generic;
using HillDrive.UI;
using HillDrive.Vehicle;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace HillDrive.Editor
{
    public static class MainMenuBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        [MenuItem("HillDrive/7. Build Main Menu Scene")]
        public static void BuildMainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Left-focused Camera looking at the 3D Turntable on the left side
            var cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = new Color(0.08f, 0.11f, 0.16f);
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.transform.position = new Vector3(-2.6f, 1.55f, -5.6f);
                cam.transform.rotation = Quaternion.Euler(9f, 12f, 0f);
                cam.fieldOfView = 44f;
            }

            // 3D Turntable positioned on the left side of the screen
            var turntable = new GameObject("TharTurntable");
            turntable.transform.position = new Vector3(-2.4f, 0.15f, 0.5f);
            turntable.transform.rotation = Quaternion.Euler(0f, 135f, 0f);

            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plinth.name = "ShowroomPlinth";
            plinth.transform.SetParent(turntable.transform, false);
            plinth.transform.localPosition = new Vector3(0f, -0.14f, 0f);
            plinth.transform.localScale = new Vector3(4.8f, 0.14f, 4.8f);
            var plinthMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_StoneWall.mat");
            if (plinthMat != null) plinth.GetComponent<Renderer>().sharedMaterial = plinthMat;

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif

            var canvasGo = new GameObject("MainMenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var bg = CreateRect("Backdrop", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.06f, 0.09f, 0.15f);

            // Left-Side Title header
            var titleRect = CreateRect("Title", bg, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(380f, -68f), new Vector2(720f, 85f));
            CreateTmp("TitleText", titleRect, "HILLDRIVE: UTTARAKHAND", 44, new Color(0.98f, 0.82f, 0.24f));
            var subRect = CreateRect("Subtitle", bg, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(380f, -114f), new Vector2(720f, 38f));
            CreateTmp("SubText", subRect, "EXTREME MOUNTAIN EXPEDITION", 20, new Color(0.80f, 0.86f, 0.94f));

            // LEFT SIDE: Vehicle Selector Bar under the 3D turntable
            var vehBar = CreateRect("VehicleSelectorBar", bg, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(460f, 115f), new Vector2(840f, 95f));
            vehBar.gameObject.AddComponent<Image>().color = new Color(0.07f, 0.10f, 0.14f, 0.92f);

            var prevRect = CreateRect("PrevVehicleBtn", vehBar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(62f, 0f), new Vector2(92f, 72f));
            prevRect.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.22f, 0.30f, 1f);
            var prevBtn = prevRect.gameObject.AddComponent<Button>();
            CreateTmp("L", prevRect, "<", 38, Color.white);

            var nextRect = CreateRect("NextVehicleBtn", vehBar, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-62f, 0f), new Vector2(92f, 72f));
            nextRect.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.22f, 0.30f, 1f);
            var nextBtn = nextRect.gameObject.AddComponent<Button>();
            CreateTmp("R", nextRect, ">", 38, Color.white);

            var vehNameR = CreateRect("VehicleName", vehBar, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 15f), new Vector2(620f, 42f));
            var vehNameTmp = CreateTmp("VN", vehNameR, "MAHINDRA THAR 4x4", 28, new Color(0.98f, 0.82f, 0.24f));

            var vehTagR = CreateRect("VehicleTagline", vehBar, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(620f, 32f));
            var vehTagTmp = CreateTmp("VT", vehTagR, "2400 Nm • Balanced Himalayan Climber", 19, new Color(0.82f, 0.88f, 0.95f));

            // RIGHT SIDE: Floating Vertical Menu Panel
            var menuPanel = CreateRect("FloatingMenuPanel", bg, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-280f, -10f), new Vector2(460f, 560f));
            menuPanel.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.13f, 0.94f);

            var menuHeader = CreateRect("MenuHeader", menuPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(420f, 46f));
            CreateTmp("H", menuHeader, "EXPEDITION MENU", 24, new Color(0.68f, 0.76f, 0.85f));

            // Button 1: START EXPEDITION (Primary Action)
            var startBtnRect = CreateRect("StartExpeditionBtn", menuPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(410f, 96f));
            startBtnRect.gameObject.AddComponent<Image>().color = new Color(0.18f, 0.65f, 0.32f, 1f);
            var startBtn = startBtnRect.gameObject.AddComponent<Button>();
            CreateTmp("Txt", startBtnRect, ">  START GAME", 32, Color.white);

            // Button 2: SELECT ROUTE
            var routeBtnRect = CreateRect("SelectRouteBtn", menuPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -245f), new Vector2(410f, 85f));
            routeBtnRect.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.22f, 0.30f, 1f);
            var routeBtn = routeBtnRect.gameObject.AddComponent<Button>();
            CreateTmp("Txt", routeBtnRect, "SELECT MAP", 27, Color.white);

            // Button 3: SETTINGS
            var settingsBtnRect = CreateRect("SettingsBtn", menuPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -345f), new Vector2(410f, 85f));
            settingsBtnRect.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.22f, 0.30f, 1f);
            var settingsBtn = settingsBtnRect.gameObject.AddComponent<Button>();
            CreateTmp("Txt", settingsBtnRect, "SETTINGS", 27, Color.white);

            // Button 4: QUIT
            var quitBtnRect = CreateRect("QuitBtn", menuPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -445f), new Vector2(410f, 75f));
            quitBtnRect.gameObject.AddComponent<Image>().color = new Color(0.24f, 0.14f, 0.16f, 1f);
            var quitBtn = quitBtnRect.gameObject.AddComponent<Button>();
            CreateTmp("Txt", quitBtnRect, "QUIT", 25, new Color(0.95f, 0.45f, 0.45f));

            // MODAL OVERLAY 1: Route Selection Drawer
            var routeDrawer = CreateRect("RouteSelectionDrawer", bg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            routeDrawer.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.05f, 0.08f, 0.95f);

            var routeTitle = CreateRect("RouteTitle", routeDrawer, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -65f), new Vector2(800f, 60f));
            CreateTmp("T", routeTitle, "SELECT EXPEDITION ROUTE", 40, new Color(0.98f, 0.82f, 0.24f));

            var closeRouteBtnRect = CreateRect("CloseRouteBtn", routeDrawer, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -65f), new Vector2(80f, 80f));
            closeRouteBtnRect.gameObject.AddComponent<Image>().color = new Color(0.25f, 0.15f, 0.15f, 1f);
            var closeRouteBtn = closeRouteBtnRect.gameObject.AddComponent<Button>();
            CreateTmp("X", closeRouteBtnRect, "X", 36, Color.white);

            var (btnUk, ukBest) = CreateMapCard(routeDrawer, "Card_Uttarakhand", new Vector2(-540f, -20f),
                "UTTARAKHAND ROUTE (7.35 km)", "Main Map - Alaknanda Gorge\nNarrow Road - Traffic - Dynamic Weather", new Color(0.85f, 0.45f, 0.10f), 480f);

            var (btnNaini, nainiBest) = CreateMapCard(routeDrawer, "Card_Nainital", new Vector2(0f, -20f),
                "HALDWANI -> NAINITAL (NH-109)", "3.8 km GPS Route - Hairpins\nJeolikote - Forest Road - Naini Lake", new Color(0.16f, 0.42f, 0.68f), 480f);

            var (btnHill, hillBest) = CreateMapCard(routeDrawer, "Card_Foothills", new Vector2(540f, -20f),
                "HIMALAYAN FOOTHILLS", "4.6 km Mountain Ascent\nCliff Drops • Tight Hairpin Bends", new Color(0.16f, 0.52f, 0.30f), 480f);

            routeDrawer.gameObject.SetActive(false);

            // MODAL OVERLAY 2: Settings Drawer
            var settingsDrawer = CreateRect("SettingsDrawer", bg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            settingsDrawer.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.05f, 0.08f, 0.95f);

            var setPanel = CreateRect("SetPanel", settingsDrawer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 520f));
            setPanel.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.12f, 0.17f, 0.98f);

            var setTitle = CreateRect("SetTitle", setPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(600f, 50f));
            CreateTmp("T", setTitle, "SETTINGS", 36, new Color(0.98f, 0.82f, 0.24f));

            var closeSetBtnRect = CreateRect("CloseSetBtn", setPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-45f, -45f), new Vector2(65f, 65f));
            closeSetBtnRect.gameObject.AddComponent<Image>().color = new Color(0.25f, 0.15f, 0.15f, 1f);
            var closeSetBtn = closeSetBtnRect.gameObject.AddComponent<Button>();
            CreateTmp("X", closeSetBtnRect, "X", 32, Color.white);

            var steerSideBtnRect = CreateRect("SteerSideBtn", setPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(600f, 90f));
            steerSideBtnRect.gameObject.AddComponent<Image>().color = new Color(0.18f, 0.25f, 0.35f, 1f);
            var steerSideBtn = steerSideBtnRect.gameObject.AddComponent<Button>();
            var steerSideTmp = CreateTmp("Txt", steerSideBtnRect, "STEERING: RIGHT SIDE (RECOMMENDED)", 24, Color.white);

            var qualityBtnRect = CreateRect("QualityBtn", setPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(600f, 90f));
            qualityBtnRect.gameObject.AddComponent<Image>().color = new Color(0.18f, 0.25f, 0.35f, 1f);
            var qualityBtn = qualityBtnRect.gameObject.AddComponent<Button>();
            var qualityTmp = CreateTmp("Txt", qualityBtnRect, "GRAPHICS: HIGH", 24, Color.white);

            settingsDrawer.gameObject.SetActive(false);

            // Wire Controller
            var ctrl = canvasGo.AddComponent<MainMenuController>();
            var so = new SerializedObject(ctrl);

            so.FindProperty("previewTurntable").objectReferenceValue = turntable.transform;
            so.FindProperty("prevVehicleButton").objectReferenceValue = prevBtn;
            so.FindProperty("nextVehicleButton").objectReferenceValue = nextBtn;
            so.FindProperty("vehicleNameLabel").objectReferenceValue = vehNameTmp;
            so.FindProperty("vehicleTaglineLabel").objectReferenceValue = vehTagTmp;

            so.FindProperty("startExpeditionButton").objectReferenceValue = startBtn;
            so.FindProperty("selectRouteButton").objectReferenceValue = routeBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;

            so.FindProperty("routeSelectionDrawer").objectReferenceValue = routeDrawer.gameObject;
            so.FindProperty("closeRouteDrawerButton").objectReferenceValue = closeRouteBtn;
            so.FindProperty("playUttarakhandButton").objectReferenceValue = btnUk;
            so.FindProperty("playNainitalButton").objectReferenceValue = btnNaini;
            so.FindProperty("playFoothillsButton").objectReferenceValue = btnHill;
            so.FindProperty("uttarakhandBestText").objectReferenceValue = ukBest;
            so.FindProperty("nainitalBestText").objectReferenceValue = nainiBest;
            so.FindProperty("foothillsBestText").objectReferenceValue = hillBest;

            so.FindProperty("settingsDrawer").objectReferenceValue = settingsDrawer.gameObject;
            so.FindProperty("closeSettingsDrawerButton").objectReferenceValue = closeSetBtn;
            so.FindProperty("toggleSteeringSideButton").objectReferenceValue = steerSideBtn;
            so.FindProperty("steeringSideLabel").objectReferenceValue = steerSideTmp;
            so.FindProperty("toggleQualityButton").objectReferenceValue = qualityBtn;
            so.FindProperty("qualityLabel").objectReferenceValue = qualityTmp;

            so.ApplyModifiedProperties();

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Ensure scenes in Build Settings
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/UttarakhandRoute.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/HaldwaniNainital.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/HillDrive.unity", true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();

            Debug.Log("[MainMenuBuilder] Successfully generated modern MainMenu.unity with 15-vehicle showcase and clean layout!");
        }

        private static (Button playBtn, TextMeshProUGUI bestText) CreateMapCard(
            Transform parent, string name, Vector2 pos, string title, string desc, Color accentCol, float cardWidth)
        {
            var card = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(cardWidth, 440f));
            card.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.12f, 0.16f, 0.94f);

            var bar = CreateRect("TopBar", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -5f), new Vector2(cardWidth, 10f));
            bar.gameObject.AddComponent<Image>().color = accentCol;

            var titleR = CreateRect("Title", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(cardWidth - 40f, 66f));
            CreateTmp("T", titleR, title, 25, Color.white);

            var descR = CreateRect("Desc", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 25f), new Vector2(cardWidth - 50f, 130f));
            CreateTmp("D", descR, desc, 19, new Color(0.78f, 0.84f, 0.90f));

            var bestR = CreateRect("Best", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -68f), new Vector2(cardWidth - 80f, 44f));
            var bestTmp = CreateTmp("B", bestR, "BEST: --:--", 22, new Color(0.98f, 0.82f, 0.24f));

            var btnR = CreateRect("DriveBtn", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(cardWidth - 80f, 78f));
            btnR.gameObject.AddComponent<Image>().color = accentCol;
            var btn = btnR.gameObject.AddComponent<Button>();
            CreateTmp("BtnText", btnR, "DRIVE NOW", 28, Color.white);

            return (btn, bestTmp);
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static TextMeshProUGUI CreateTmp(string name, Transform parent, string text, float size, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = col;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }
    }
}
