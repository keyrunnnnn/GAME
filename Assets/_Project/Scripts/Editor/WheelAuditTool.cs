#if UNITY_EDITOR
using System.IO;
using System.Text;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HillDrive.Editor
{
    /// <summary>
    /// Part C: Binds WheelVisualBinder on all available gameplay prefabs and captures
    /// steered wheel audit screenshots in Docs/WheelAudit/<Id>.png.
    /// </summary>
    public static class WheelAuditTool
    {
        [MenuItem("HillDrive/Catalog/Bind All Wheel Visuals")]
        public static void BindAllWheelVisuals()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Id | Wheels Separate? | Fixed? | Notes");
            int boundCount = 0;

            foreach (var v in VehicleCatalog.Vehicles)
            {
                if (!v.IsAvailable) continue;
                string gpPath = $"Assets/Resources/{v.ResourcePath}.prefab";
                var root = PrefabUtility.LoadPrefabContents(gpPath);
                if (root == null) continue;

                var binder = root.GetComponent<WheelVisualBinder>();
                if (binder == null) binder = root.AddComponent<WheelVisualBinder>();

                bool ok = binder.BindWheels(alignWheelColliders: true);
                if (ok) boundCount++;

                sb.AppendLine($"{v.Id} | {(binder.HasFusedWheels ? "NO (Fused)" : "YES")} | {ok} | {binder.AuditNotes}");
                PrefabUtility.SaveAsPrefabAsset(root, gpPath);
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[HD/Wheels] Bound {boundCount} vehicles:\n{sb}");
        }

        [MenuItem("HillDrive/Audit/Capture Wheel Screenshots")]
        public static void CaptureWheelAuditScreenshots()
        {
            string outDir = "Docs/WheelAudit";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            string prevScene = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.transform.position = Vector3.zero;
            plane.transform.localScale = new Vector3(4f, 1f, 4f);

            var cam = Camera.main;
            cam.transform.position = new Vector3(2.85f, 1.15f, 2.75f);
            cam.transform.LookAt(new Vector3(0.45f, 0.45f, 1.15f));

            int w = 1024, h = 640;
            var rt = new RenderTexture(w, h, 24);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            cam.targetTexture = rt;

            int count = 0;
            foreach (var v in VehicleCatalog.Vehicles)
            {
                if (!v.IsAvailable) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/{v.ResourcePath}.prefab");
                if (prefab == null) continue;

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.transform.position = Vector3.zero;
                inst.transform.rotation = Quaternion.identity;

                // Simulate 25-deg right steer on front visual wheels for screenshot inspection
                var car = inst.GetComponent<CarController>();
                if (car != null)
                {
                    if (car.FrontLeft.visualTransform != null)
                        car.FrontLeft.visualTransform.localRotation = Quaternion.Euler(0f, 25f, 0f);
                    if (car.FrontRight.visualTransform != null)
                        car.FrontRight.visualTransform.localRotation = Quaternion.Euler(0f, 25f, 0f);
                }

                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = null;

                File.WriteAllBytes(Path.Combine(outDir, $"{v.Id}.png"), tex.EncodeToPNG());
                count++;
                Object.DestroyImmediate(inst);
            }

            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);

            if (!string.IsNullOrEmpty(prevScene))
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);

            Debug.Log($"[HD/Wheels] Captured {count} wheel audit screenshots in {outDir}/");
        }
    }
}
#endif
