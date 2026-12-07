#if UNITY_EDITOR
using System.Collections.Generic;
using HillDrive.CameraSystem;
using HillDrive.Environment;
using HillDrive.Gameplay;
using HillDrive.InputSystem;
using HillDrive.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HillDrive.Editor
{
    public static class Phase3UiAndSceneParity
    {
        [MenuItem("HillDrive/UI/Apply Phase 3 Parity & Font Fallback")]
        public static void ApplyAll()
        {
            SetupDevanagariFallbackFont();
            FixMainMenuScene();
            string canvasPrefabPath = BuildAndCleanModernHudPrefab();
            UpgradeGameplayScenes(canvasPrefabPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Phase3Parity] Applied Devanagari fallback, MainMenu fixes, and HUD parity across all gameplay scenes.");
        }

        private static void SetupDevanagariFallbackFont()
        {
            Font ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/DevanagariFallback.ttf");
            TMP_FontAsset mainFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (ttf == null || mainFont == null)
            {
                Debug.LogWarning("[Phase3Parity] Missing DevanagariFallback.ttf or LiberationSans SDF.asset");
                return;
            }

            string fallbackPath = "Assets/_Project/Fonts/DevanagariFallback SDF.asset";
            TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fallbackPath);
            if (fallback == null)
            {
                fallback = TMP_FontAsset.CreateFontAsset(ttf);
                fallback.name = "DevanagariFallback SDF";
                fallback.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                AssetDatabase.CreateAsset(fallback, fallbackPath);
            }

            if (mainFont.fallbackFontAssetTable == null)
                mainFont.fallbackFontAssetTable = new List<TMP_FontAsset>();

            if (!mainFont.fallbackFontAssetTable.Contains(fallback))
                mainFont.fallbackFontAssetTable.Add(fallback);

            EditorUtility.SetDirty(mainFont);
            EditorUtility.SetDirty(fallback);
        }

        private static void FixMainMenuScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);

            // Delete dead MainMenuStaticCanvas
            var deadCanvas = GameObject.Find("MainMenuStaticCanvas");
            if (deadCanvas != null) Object.DestroyImmediate(deadCanvas);

            // Fix unsupported box-glyphs in TMP texts
            foreach (var tmp in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include))
            {
                if (string.IsNullOrEmpty(tmp.text)) continue;
                string fixedText = tmp.text
                    .Replace("\u25B6", ">")
                    .Replace("\u2715", "X")
                    .Replace("\u2192", "->")
                    .Replace("\u26A0\uFE0F", "!")
                    .Replace("\u26A0", "!");
                if (fixedText != tmp.text)
                {
                    tmp.text = fixedText;
                    EditorUtility.SetDirty(tmp);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static string BuildAndCleanModernHudPrefab()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/UttarakhandRoute.unity", OpenSceneMode.Single);
            var canvasGo = GameObject.Find("HillDriveCanvas");
            if (canvasGo == null) return null;

            CleanCanvasHierarchy(canvasGo);

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs/UI"))
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "UI");

            string prefabPath = "Assets/_Project/Prefabs/UI/HillDriveCanvas.prefab";
            PrefabUtility.SaveAsPrefabAssetAndConnect(canvasGo, prefabPath, InteractionMode.AutomatedAction);

            EnsureGameplayManagersAndBindings(scene, canvasGo);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return prefabPath;
        }

        private static void CleanCanvasHierarchy(GameObject canvasGo)
        {
            // Remove dead CliffEdgeVignette
            var vig = canvasGo.transform.Find("CliffEdgeVignette");
            if (vig != null) Object.DestroyImmediate(vig.gameObject);

            // Add SafeAreaFitter to SafeAreaRoot
            var safeRoot = canvasGo.transform.Find("SafeAreaRoot");
            if (safeRoot != null && safeRoot.GetComponent<SafeAreaFitter>() == null)
                safeRoot.gameObject.AddComponent<SafeAreaFitter>();

            // Relabel GarageBtn -> MAIN MENU, ReverseButton/Label -> REV, strip emoji warnings
            foreach (var tmp in canvasGo.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp.transform.parent != null && tmp.transform.parent.name == "GarageBtn")
                    tmp.text = "MAIN MENU";
                else if (tmp.transform.parent != null && tmp.transform.parent.name == "ReverseButton" && tmp.text == "R")
                    tmp.text = "REV";

                if (!string.IsNullOrEmpty(tmp.text))
                    tmp.text = tmp.text.Replace("\u26A0\uFE0F ", "! ").Replace("\u26A0 ", "! ").Replace("\u26A0", "!");
                EditorUtility.SetDirty(tmp);
            }
        }

        private static void UpgradeGameplayScenes(string canvasPrefabPath)
        {
            GameObject canvasPrefab = !string.IsNullOrEmpty(canvasPrefabPath)
                ? AssetDatabase.LoadAssetAtPath<GameObject>(canvasPrefabPath)
                : null;

            string[] scenes =
            {
                "Assets/_Project/Scenes/DevprayagRoute.unity",
                "Assets/_Project/Scenes/HaldwaniNainital.unity",
                "Assets/_Project/Scenes/HillDrive.unity"
            };

            foreach (string sPath in scenes)
            {
                var scene = EditorSceneManager.OpenScene(sPath, OpenSceneMode.Single);
                bool isLegacyMap = sPath.Contains("HaldwaniNainital") || sPath.Contains("HillDrive");

                var existingCanvas = GameObject.Find("HillDriveCanvas");
                if (isLegacyMap && canvasPrefab != null)
                {
                    if (existingCanvas != null) Object.DestroyImmediate(existingCanvas);
                    existingCanvas = (GameObject)PrefabUtility.InstantiatePrefab(canvasPrefab);
                    existingCanvas.name = "HillDriveCanvas";
                }
                else if (existingCanvas != null)
                {
                    CleanCanvasHierarchy(existingCanvas);
                }

                // Remove HOOD mode from CameraManager on legacy maps (keep CHASE + FPV)
                var camMgr = Object.FindAnyObjectByType<CameraManager>();
                if (camMgr != null)
                {
                    var so = new SerializedObject(camMgr);
                    var modesProp = so.FindProperty("modes");
                    if (modesProp != null && modesProp.arraySize > 2)
                    {
                        for (int i = modesProp.arraySize - 1; i >= 0; i--)
                        {
                            var nameProp = modesProp.GetArrayElementAtIndex(i).FindPropertyRelative("displayName");
                            if (nameProp != null && nameProp.stringValue.ToUpperInvariant().Contains("HOOD"))
                                modesProp.DeleteArrayElementAtIndex(i);
                        }
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                EnsureGameplayManagersAndBindings(scene, existingCanvas);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static void EnsureGameplayManagersAndBindings(UnityEngine.SceneManagement.Scene scene, GameObject canvasGo)
        {
            var qualityCtrl = Object.FindAnyObjectByType<QualityPresetController>();
            if (qualityCtrl == null)
            {
                var qGo = new GameObject("QualityPresetController");
                qualityCtrl = qGo.AddComponent<QualityPresetController>();
            }

            if (canvasGo == null) return;

            var hud = canvasGo.GetComponentInChildren<DriveHudController>(true);
            var inputProv = canvasGo.GetComponentInChildren<CarInputProvider>(true);
            var cliffHud = canvasGo.GetComponentInChildren<CliffEdgeHudUI>(true);
            var progress = Object.FindAnyObjectByType<RouteProgressManager>();
            var weather = Object.FindAnyObjectByType<WeatherAndAtmosphereController>();
            var camMgr = Object.FindAnyObjectByType<CameraManager>();

            if (hud != null)
            {
                var so = new SerializedObject(hud);
                AssignProp(so, "progressManager", progress);
                AssignProp(so, "weatherController", weather);
                AssignProp(so, "cameraManager", camMgr);
                AssignProp(so, "inputProvider", inputProv);
                AssignProp(so, "qualityController", qualityCtrl);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (inputProv != null)
            {
                var so = new SerializedObject(inputProv);
                AssignProp(so, "cameraManager", camMgr);
                AssignProp(so, "weatherController", weather);
                AssignProp(so, "hudController", hud);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (cliffHud != null)
            {
                EditorUtility.SetDirty(cliffHud);
            }
        }

        private static void AssignProp(SerializedObject so, string propName, Object val)
        {
            var p = so.FindProperty(propName);
            if (p != null && val != null) p.objectReferenceValue = val;
        }
    }
}
#endif
