#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HillDrive.Editor
{
    /// <summary>
    /// Retrofits 3-level LODGroups onto unpacked roadside props in UttarakhandRoute.unity
    /// (and shared helper for JoshimathBugyalRoute.unity) while skipping gameplay-critical props.
    /// </summary>
    public static class UttarakhandLodRetrofit
    {
        private const string ScenePath = "Assets/_Project/Scenes/UttarakhandRoute.unity";
        private const string MeshOutDir = "Assets/_Project/GeneratedMeshes/PropLods";

        private static readonly string[] ContainerKeywords =
        {
            "trees", "rocks", "roadsideprops", "signage", "vegetation"
        };

        private static readonly string[] GameplayCriticalKeywords =
        {
            "hazard", "fuelpickup", "fueljerrycan", "sign_speed", "sign_sharp",
            "roadblock", "livestock", "bay", "checkpoint", "spline", "terrain",
            "traffic", "car", "vehicle", "camera", "canvas", "hud", "road"
        };

        [MenuItem("HillDrive/Add LODGroups to Uttarakhand Props")]
        public static void RunMenu()
        {
            var (processed, added, skipped) = RetrofitScene(ScenePath);
            Debug.Log($"[UttarakhandLodRetrofit] {processed} props processed, {added} LODGroups added, {skipped} skipped.");
        }

        public static (int processed, int added, int skipped) RetrofitScene(string scenePath)
        {
            if (!Directory.Exists(MeshOutDir))
                Directory.CreateDirectory(MeshOutDir);

            Scene sc = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var cache50 = new Dictionary<Mesh, Mesh>();
            var cache15 = new Dictionary<Mesh, Mesh>();

            int processed = 0;
            int added = 0;
            int skipped = 0;

            var containers = new HashSet<Transform>();
            foreach (var rootGo in sc.GetRootGameObjects())
            {
                CollectPropContainers(rootGo.transform, containers);
            }

            var candidateProps = new HashSet<GameObject>();
            foreach (var container in containers)
            {
                foreach (Transform child in container)
                    candidateProps.Add(child.gameObject);
            }

            foreach (var prop in candidateProps)
            {
                if (prop == null) continue;
                processed++;

                if (prop.GetComponent<LODGroup>() != null || prop.GetComponentInParent<LODGroup>() != null)
                {
                    skipped++;
                    continue;
                }

                if (IsGameplayCriticalOrExcluded(prop))
                {
                    skipped++;
                    continue;
                }

                var mfs = prop.GetComponentsInChildren<MeshFilter>(false);
                int totalTris = 0;
                foreach (var mf in mfs)
                {
                    if (mf != null && mf.sharedMesh != null)
                        totalTris += mf.sharedMesh.triangles.Length / 3;
                }

                if (totalTris < 200)
                {
                    skipped++;
                    continue;
                }

                if (Add3LevelLodGroup(prop, cache50, cache15))
                    added++;
                else
                    skipped++;
            }

            if (added > 0)
            {
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
            }

            return (processed, added, skipped);
        }

        private static void CollectPropContainers(Transform t, HashSet<Transform> containers)
        {
            if (t == null) return;
            string lower = t.name.ToLowerInvariant();

            bool matchesName = false;
            foreach (string kw in ContainerKeywords)
            {
                if (lower.Contains(kw)) { matchesName = true; break; }
            }

            if ((matchesName || t.childCount > 50) && !IsGameplayCriticalOrExcluded(t.gameObject))
            {
                containers.Add(t);
                return;
            }

            foreach (Transform child in t)
                CollectPropContainers(child, containers);
        }

        private static bool IsGameplayCriticalOrExcluded(GameObject go)
        {
            string lower = go.name.ToLowerInvariant();
            foreach (string kw in GameplayCriticalKeywords)
            {
                if (lower.Contains(kw)) return true;
            }
            if (go.GetComponent<Terrain>() != null) return true;
            if (go.GetComponent<Camera>() != null) return true;
            return false;
        }

        private static bool Add3LevelLodGroup(GameObject prop, Dictionary<Mesh, Mesh> cache50, Dictionary<Mesh, Mesh> cache15)
        {
            var lod0Renderers = prop.GetComponentsInChildren<MeshRenderer>(false);
            if (lod0Renderers == null || lod0Renderers.Length == 0) return false;

            var lod1Renderers = new List<Renderer>(lod0Renderers.Length);
            var lod2Renderers = new List<Renderer>(lod0Renderers.Length);

            foreach (var mr in lod0Renderers)
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Mesh src = mf.sharedMesh;

                if (!EnsureReadable(src)) continue;

                Mesh m50 = GetOrCreateDecimated(src, 0.50f, "LOD1", cache50);
                Mesh m15 = GetOrCreateDecimated(src, 0.15f, "LOD2", cache15);
                if (m50 == null || m15 == null) continue;

                var r1 = CreateLodSibling(mr, mf, m50, "_LOD1");
                var r2 = CreateLodSibling(mr, mf, m15, "_LOD2");
                lod1Renderers.Add(r1);
                lod2Renderers.Add(r2);
            }

            if (lod1Renderers.Count == 0) return false;

            var lg = prop.AddComponent<LODGroup>();
            lg.SetLODs(new[]
            {
                new LOD(0.60f, lod0Renderers),
                new LOD(0.20f, lod1Renderers.ToArray()),
                new LOD(0.05f, lod2Renderers.ToArray())
            });
            lg.RecalculateBounds();
            return true;
        }

        private static Renderer CreateLodSibling(MeshRenderer srcMr, MeshFilter srcMf, Mesh mesh, string suffix)
        {
            var go = new GameObject(srcMr.name + suffix);
            go.transform.SetParent(srcMr.transform.parent, false);
            go.transform.localPosition = srcMr.transform.localPosition;
            go.transform.localRotation = srcMr.transform.localRotation;
            go.transform.localScale = srcMr.transform.localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = srcMr.sharedMaterials;
            mr.shadowCastingMode = srcMr.shadowCastingMode;
            mr.receiveShadows = srcMr.receiveShadows;
            return mr;
        }

        private static Mesh GetOrCreateDecimated(Mesh src, float ratio, string tag, Dictionary<Mesh, Mesh> cache)
        {
            if (cache.TryGetValue(src, out var cached)) return cached;

            string safeName = $"{src.name}_{src.GetEntityId()}_{tag}.asset";
            foreach (char c in Path.GetInvalidFileNameChars()) safeName = safeName.Replace(c, '_');
            string outPath = $"{MeshOutDir}/{safeName}";

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(outPath);
            if (existing != null)
            {
                cache[src] = existing;
                return existing;
            }

            Mesh dec = MeshDecimatorAndLodUtility.DecimateMesh(src, ratio);
            if (dec == null) return null;
            dec.name = $"{src.name}_{tag}";
            AssetDatabase.CreateAsset(dec, outPath);
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(outPath);
            cache[src] = saved;
            return saved;
        }

        private static bool EnsureReadable(Mesh m)
        {
            if (m.isReadable) return true;
            string ap = AssetDatabase.GetAssetPath(m);
            if (string.IsNullOrEmpty(ap)) return false;
            if (AssetImporter.GetAtPath(ap) is ModelImporter mi && !mi.isReadable)
            {
                mi.isReadable = true;
                mi.SaveAndReimport();
            }
            return m.isReadable;
        }
    }
}
#endif
