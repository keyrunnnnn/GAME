#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEngine;

namespace HillDrive.Editor
{
    /// <summary>
    /// Validates all VehicleCatalog entries:
    /// (a) no two available vehicles share a source model,
    /// (b) every available vehicle has a model,
    /// (c) no null/error/plain-white untextured materials,
    /// (d) showcase and gameplay prefabs use the exact same source model.
    /// </summary>
    public static class VehicleModelValidator
    {
        [MenuItem("HillDrive/Validate/Vehicle Models")]
        public static void ValidateFromMenu()
        {
            if (Validate(out string report))
            {
                Debug.Log($"[HD/Menu] Vehicle Models validation PASSED:\n{report}");
            }
            else
            {
                Debug.LogError($"[HD/Menu] Vehicle Models validation FAILED:\n{report}");
            }
        }

        public static bool Validate(out string report)
        {
            var sb = new StringBuilder();
            var usedModels = new Dictionary<string, string>();
            bool ok = true;
            int checkedCount = 0;

            foreach (var v in VehicleCatalog.Vehicles)
            {
                if (!v.IsAvailable)
                {
                    sb.AppendLine($"SKIP [{v.Id}]: Marked unavailable (missing/unimported model: {v.SourceModelPath})");
                    continue;
                }

                checkedCount++;
                string gpPath = $"Assets/Resources/{v.ResourcePath}.prefab";
                string scPath = $"Assets/Resources/{v.ShowcasePath}.prefab";
                var gp = AssetDatabase.LoadAssetAtPath<GameObject>(gpPath);
                var sc = AssetDatabase.LoadAssetAtPath<GameObject>(scPath);

                if (gp == null || sc == null)
                {
                    ok = false;
                    sb.AppendLine($"FAIL [{v.Id}]: Missing prefab (gp={(gp != null)}, sc={(sc != null)})");
                    continue;
                }

                string gpModel = GetPrimarySourceModelPath(gp);
                string scModel = GetPrimarySourceModelPath(sc);

                if (string.IsNullOrEmpty(gpModel) || string.IsNullOrEmpty(scModel))
                {
                    ok = false;
                    sb.AppendLine($"FAIL [{v.Id}]: Missing source mesh (gp='{gpModel}', sc='{scModel}')");
                    continue;
                }

                if (gpModel != scModel)
                {
                    ok = false;
                    sb.AppendLine($"FAIL [{v.Id}]: Showcase/Gameplay mismatch: sc='{scModel}' vs gp='{gpModel}'");
                }

                if (usedModels.TryGetValue(scModel, out string otherId))
                {
                    ok = false;
                    sb.AppendLine($"FAIL [{v.Id}]: Duplicate source model '{scModel}' already used by '{otherId}'");
                }
                else
                {
                    usedModels[scModel] = v.Id;
                }

                int badMats = CountBrokenMaterials(sc);
                if (badMats > 0)
                {
                    ok = false;
                    sb.AppendLine($"FAIL [{v.Id}]: {badMats} null/error/plain-white untextured materials in Showcase prefab");
                }
            }

            sb.Insert(0, $"[HD/Menu] Checked {checkedCount} available vehicles ({VehicleCatalog.Vehicles.Length - checkedCount} unavailable).\n");
            report = sb.ToString().TrimEnd();
            return ok;
        }

        private static string GetPrimarySourceModelPath(GameObject prefab)
        {
            Transform searchRoot = prefab.transform.Find("VisualModel") ?? prefab.transform.Find("Model_ReplaceableHere") ?? prefab.transform;
            foreach (var mf in searchRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                string p = AssetDatabase.GetAssetPath(mf.sharedMesh);
                if (!string.IsNullOrEmpty(p) && !p.Contains("unity_builtin") && !p.Contains("unity default resources"))
                    return p;
            }
            return null;
        }

        private static int CountBrokenMaterials(GameObject prefab)
        {
            int bad = 0;
            var seen = new HashSet<Material>();
            foreach (var mr in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                foreach (var m in mr.sharedMaterials)
                {
                    if (m == null) { bad++; continue; }
                    if (!seen.Add(m)) continue;
                    if (m.shader == null || m.shader.name == "Hidden/InternalErrorShader" || m.shader.name == "Standard") { bad++; continue; }

                    Texture tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap")
                        : (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null);
                    if (tex == null)
                    {
                        Color col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor")
                            : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.magenta);
                        string mn = m.name.ToLowerInvariant();
                        bool allowedWhite = mn.Contains("paint") || mn.Contains("chrome") || mn.Contains("white") || mn.Contains("glass") || mn.Contains("light");
                        if (!allowedWhite && col.r > 0.90f && col.g > 0.90f && col.b > 0.90f)
                            bad++;
                    }
                }
            }
            return bad;
        }
    }
}
#endif
