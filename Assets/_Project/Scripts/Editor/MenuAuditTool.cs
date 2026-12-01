#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using HillDrive.UI;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HillDrive.Editor
{
    /// <summary>
    /// Captures a MainMenu turntable screenshot for every available vehicle into Docs/MenuAudit/<Id>.png.
    /// </summary>
    public static class MenuAuditTool
    {
        [MenuItem("HillDrive/Audit/Capture Menu Screenshots")]
        public static void CaptureAllMenuScreenshots()
        {
            string outDir = "Docs/MenuAudit";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            string prevScene = EditorSceneManager.GetActiveScene().path;
            var menuScene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);

            var controller = Object.FindAnyObjectByType<MainMenuController>();
            var turntable = GameObject.Find("TharTurntable")?.transform;
            var cam = Camera.main;

            if (turntable == null || cam == null)
            {
                Debug.LogError("[HD/Menu] Could not find TharTurntable or Main Camera in MainMenu.unity.");
                return;
            }

            // Remove any leftover static Showcase_* object in MainMenu.unity
            var staticScorpio = GameObject.Find("Showcase_ScorpioCar");
            if (staticScorpio != null)
            {
                Object.DestroyImmediate(staticScorpio);
                EditorSceneManager.MarkSceneDirty(menuScene);
                EditorSceneManager.SaveScene(menuScene);
                Debug.Log("[HD/Menu] Removed leftover static Showcase_ScorpioCar from MainMenu.unity.");
            }

            int width = 1280;
            int height = 720;
            var rt = new RenderTexture(width, height, 24);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            var prevRt = cam.targetTexture;
            cam.targetTexture = rt;

            var captured = new List<string>();
            foreach (var v in VehicleCatalog.Vehicles)
            {
                if (!v.IsAvailable) continue;
                string scPath = $"Assets/Resources/{v.ShowcasePath}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(scPath);
                if (prefab == null) continue;

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, turntable);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;

                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;

                string pngPath = Path.Combine(outDir, $"{v.Id}.png");
                File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                captured.Add(pngPath);

                Object.DestroyImmediate(inst);
            }

            cam.targetTexture = prevRt;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);

            if (!string.IsNullOrEmpty(prevScene) && prevScene != "Assets/_Project/Scenes/MainMenu.unity")
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            Debug.Log($"[HD/Menu] Captured {captured.Count} menu audit screenshots in {outDir}/");
        }
    }
}
#endif
