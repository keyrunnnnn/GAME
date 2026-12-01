using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using TMPro;

namespace HillDrive.Editor
{
    /// <summary>
    /// Optimizes vehicle model/texture import settings, menu scene lighting/shadows,
    /// static/dynamic Canvas separation, and cached fake blob shadow for 60 FPS mobile menu.
    /// </summary>
    public static class MenuOptimizationUtility
    {
        private const string BlobTexPath = "Assets/_Project/UI/MenuBlobShadow.png";
        private const string BlobMatPath = "Assets/_Project/Materials/Mat_MenuBlobShadow.mat";

        [MenuItem("HillDrive/Optimize Menu Assets & Scene")]
        public static void OptimizeAll()
        {
            OptimizeVehicleModels();
            OptimizeVehicleTextures();
            OptimizeMainMenuScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MenuOptimizationUtility] Completed full menu asset & scene optimization!");
        }

        private static void OptimizeVehicleModels()
        {
            var modelGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Models/Vehicles" });
            int changed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in modelGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (imp == null) continue;

                    bool dirty = false;
                    if (imp.meshCompression != ModelImporterMeshCompression.High)
                    {
                        imp.meshCompression = ModelImporterMeshCompression.High;
                        dirty = true;
                    }
                    if (imp.isReadable)
                    {
                        imp.isReadable = false;
                        dirty = true;
                    }
                    if (imp.importCameras) { imp.importCameras = false; dirty = true; }
                    if (imp.importLights) { imp.importLights = false; dirty = true; }
                    if (imp.importAnimation) { imp.importAnimation = false; dirty = true; }

                    if (dirty)
                    {
                        imp.SaveAndReimport();
                        changed++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            Debug.Log($"[MenuOptimizationUtility] Optimized {changed}/{modelGuids.Length} vehicle models (High MeshCompression, Read/Write OFF).");
        }

        private static void OptimizeVehicleTextures()
        {
            var texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Models/Vehicles" });
            int changed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in texGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (imp == null) continue;

                    bool dirty = false;
                    if (imp.maxTextureSize > 1024)
                    {
                        imp.maxTextureSize = 1024;
                        dirty = true;
                    }
                    if (!imp.mipmapEnabled)
                    {
                        imp.mipmapEnabled = true;
                        dirty = true;
                    }
                    if (imp.isReadable)
                    {
                        imp.isReadable = false;
                        dirty = true;
                    }

                    var androidSettings = imp.GetPlatformTextureSettings("Android");
                    if (!androidSettings.overridden || androidSettings.maxTextureSize > 1024 || androidSettings.format != TextureImporterFormat.ASTC_6x6)
                    {
                        androidSettings.name = "Android";
                        androidSettings.overridden = true;
                        androidSettings.maxTextureSize = 1024;
                        androidSettings.format = TextureImporterFormat.ASTC_6x6;
                        androidSettings.textureCompression = TextureImporterCompression.Compressed;
                        imp.SetPlatformTextureSettings(androidSettings);
                        dirty = true;
                    }

                    if (dirty)
                    {
                        imp.SaveAndReimport();
                        changed++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            Debug.Log($"[MenuOptimizationUtility] Optimized {changed}/{texGuids.Length} vehicle textures (1024px max, ASTC 6x6, Mipmaps ON, Read/Write OFF).");
        }

        public static void OptimizeMainMenuScene()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path != "Assets/_Project/Scenes/MainMenu.unity")
            {
                activeScene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            }

            // 1. Disable real-time shadows on Directional Light & extra lights
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                light.shadows = LightShadows.None;
                EditorUtility.SetDirty(light);
            }

            // 2. Disable any Volume/PostProcessing in MainMenu
            foreach (var vol in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                vol.enabled = false;
                vol.gameObject.SetActive(false);
                EditorUtility.SetDirty(vol);
            }

            // 3. Add cached fake blob shadow quad under TharTurntable
            var turntable = GameObject.Find("TharTurntable");
            if (turntable != null)
            {
                var oldBlob = turntable.transform.Find("MenuBlobShadow");
                if (oldBlob != null) Object.DestroyImmediate(oldBlob.gameObject);

                Material blobMat = EnsureBlobShadowMaterial();
                var blobQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                blobQuad.name = "MenuBlobShadow";
                blobQuad.transform.SetParent(turntable.transform, false);
                blobQuad.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                blobQuad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                blobQuad.transform.localScale = new Vector3(2.8f, 5.2f, 1f);
                var col = blobQuad.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
                var mr = blobQuad.GetComponent<MeshRenderer>();
                mr.sharedMaterial = blobMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            // 4. Disable RaycastTarget on all non-interactive Images and TextMeshProUGUI
            var mainCanvas = GameObject.Find("MainMenuCanvas")?.GetComponent<Canvas>();
            if (mainCanvas != null)
            {
                foreach (var img in mainCanvas.GetComponentsInChildren<Image>(true))
                {
                    if (img.GetComponent<Button>() == null && img.GetComponentInParent<Button>() == null)
                    {
                        img.raycastTarget = false;
                    }
                    else if (img.GetComponent<Button>() == null)
                    {
                        img.raycastTarget = false;
                    }
                }
                foreach (var tmp in mainCanvas.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    tmp.raycastTarget = false;
                }
                EditorUtility.SetDirty(mainCanvas.gameObject);

                // 5. Split Static UI into a separate MainMenuStaticCanvas so dynamic label updates don't dirty static elements
                EnsureStaticCanvasSplit(mainCanvas);
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
        }

        private static void EnsureStaticCanvasSplit(Canvas dynamicCanvas)
        {
            var existingStatic = GameObject.Find("MainMenuStaticCanvas");
            if (existingStatic == null)
            {
                var staticGo = new GameObject("MainMenuStaticCanvas");
                var c = staticGo.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = dynamicCanvas.sortingOrder - 1;
                var srcScaler = dynamicCanvas.GetComponent<CanvasScaler>();
                if (srcScaler != null)
                {
                    var dstScaler = staticGo.AddComponent<CanvasScaler>();
                    dstScaler.uiScaleMode = srcScaler.uiScaleMode;
                    dstScaler.referenceResolution = srcScaler.referenceResolution;
                    dstScaler.screenMatchMode = srcScaler.screenMatchMode;
                    dstScaler.matchWidthOrHeight = srcScaler.matchWidthOrHeight;
                }
                existingStatic = staticGo;
            }

            // Move purely static title/subtitle texts onto MainMenuStaticCanvas if they still live on dynamicCanvas
            string[] staticNames = { "TitleText", "SubtitleText", "BrandTitle", "BrandSubtitle" };
            foreach (string n in staticNames)
            {
                var t = dynamicCanvas.transform.Find(n);
                if (t != null) t.SetParent(existingStatic.transform, true);
            }
        }

        private static Material EnsureBlobShadowMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(BlobMatPath);
            if (mat != null) return mat;

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(BlobTexPath);
            if (tex == null)
            {
                int size = 128;
                tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                Vector2 center = new Vector2(0.5f, 0.5f);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size;
                        float v = (y + 0.5f) / size;
                        float d = Vector2.Distance(new Vector2(u, v), center) * 2f;
                        float alpha = Mathf.SmoothStep(0.72f, 0f, d);
                        pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();

                string dir = Path.GetDirectoryName(BlobTexPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(BlobTexPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(BlobTexPath);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(BlobTexPath);
            }

            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Transparent");
            mat = new Material(unlitShader);
            mat.name = "Mat_MenuBlobShadow";
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);

            string matDir = Path.GetDirectoryName(BlobMatPath);
            if (!Directory.Exists(matDir)) Directory.CreateDirectory(matDir);
            AssetDatabase.CreateAsset(mat, BlobMatPath);
            return mat;
        }
    }
}
