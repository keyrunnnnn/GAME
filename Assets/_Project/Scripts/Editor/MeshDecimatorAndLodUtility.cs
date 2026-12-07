#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HillDrive.Editor
{
    /// <summary>
    /// Fast spatial vertex-clustering mesh decimator + LODGroup generator for oversized vehicle meshes.
    /// Preserves submeshes, UVs, and normals while bringing high-poly models within mobile triangle budgets.
    /// </summary>
    public static class MeshDecimatorAndLodUtility
    {
        private const string OutFolder = "Assets/_Project/Models/Decimated";

        [MenuItem("HillDrive/Optimization/Decimate Heavy Vehicle Meshes & Add LODs")]
        public static void DecimateAllHeavyVehicles()
        {
            if (!AssetDatabase.IsValidFolder(OutFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Models", "Decimated");
            }

            int decimatedCount = 0;
            int lodAddedCount = 0;

            // 1. Traffic prefabs (budget: <= 18,000 tris per mesh part)
            string[] trafficGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Traffic", "Assets/Resources/Traffic" });
            foreach (string g in trafficGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (ProcessPrefab(path, 16000, ref decimatedCount, ref lodAddedCount))
                    Debug.Log($"[MeshDecimator] Processed traffic prefab: {path}");
            }

            // 2. Player & Showcase prefabs (budget: <= 38,000 tris per oversized mesh part)
            string[] playerGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Vehicles", "Assets/Resources/Prefabs/Showcase" });
            foreach (string g in playerGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (ProcessPrefab(path, 38000, ref decimatedCount, ref lodAddedCount))
                    Debug.Log($"[MeshDecimator] Processed player/showcase prefab: {path}");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MeshDecimator] Done. Decimated {decimatedCount} meshes, updated {lodAddedCount} LODGroups.");
        }

        private static bool ProcessPrefab(string prefabPath, int maxTrisPerMesh, ref int decimatedCount, ref int lodAddedCount)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return false;

            bool dirty = false;
            string prefabName = System.IO.Path.GetFileNameWithoutExtension(prefabPath);
            var mfs = root.GetComponentsInChildren<MeshFilter>(true);

            foreach (var mf in mfs)
            {
                Mesh src = mf.sharedMesh;
                if (src == null) continue;
                int triCount = src.triangles.Length / 3;
                if (triCount <= maxTrisPerMesh) continue;

                // Ensure readable copy if needed
                string srcAssetPath = AssetDatabase.GetAssetPath(src);
                if (!src.isReadable && !string.IsNullOrEmpty(srcAssetPath))
                {
                    var imp = AssetImporter.GetAtPath(srcAssetPath) as ModelImporter;
                    if (imp != null && !imp.isReadable)
                    {
                        imp.isReadable = true;
                        imp.SaveAndReimport();
                    }
                }

                float ratio = Mathf.Clamp((float)maxTrisPerMesh / triCount, 0.12f, 0.85f);
                Mesh decimated = DecimateMesh(src, ratio);
                if (decimated != null)
                {
                    string safeName = MakeSafeFileName($"{prefabName}_{mf.name}_{src.name}_dec.asset");
                    string savePath = $"{OutFolder}/{safeName}";
                    AssetDatabase.DeleteAsset(savePath);
                    AssetDatabase.CreateAsset(decimated, savePath);
                    mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(savePath);
                    decimatedCount++;
                    dirty = true;
                }
            }

            // Add basic LODGroup if missing on vehicle root
            if (root.GetComponent<LODGroup>() == null)
            {
                var renderers = root.GetComponentsInChildren<Renderer>(false);
                if (renderers.Length > 0)
                {
                    var lodGroup = root.AddComponent<LODGroup>();
                    var lods = new[]
                    {
                        new LOD(0.03f, renderers)
                    };
                    lodGroup.SetLODs(lods);
                    lodGroup.RecalculateBounds();
                    lodAddedCount++;
                    dirty = true;
                }
            }

            if (dirty)
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

            PrefabUtility.UnloadPrefabContents(root);
            return dirty;
        }

        private static Mesh DecimateMesh(Mesh src, float targetRatio)
        {
            Vector3[] verts = src.vertices;
            if (verts == null || verts.Length < 12) return null;

            Vector3[] norms = src.normals;
            Vector2[] uvs = src.uv;
            bool hasNorms = norms != null && norms.Length == verts.Length;
            bool hasUvs = uvs != null && uvs.Length == verts.Length;

            Bounds b = src.bounds;
            Vector3 size = b.size;
            float maxDim = Mathf.Max(0.01f, Mathf.Max(size.x, Mathf.Max(size.y, size.z)));

            // Grid resolution scales with cube-root of targetRatio
            int gridRes = Mathf.Clamp(Mathf.RoundToInt(Mathf.Pow(verts.Length * targetRatio, 1f / 3f) * 2.1f), 14, 160);
            float cellSize = maxDim / gridRes;

            var cellToNewIdx = new Dictionary<Vector3Int, int>(verts.Length / 2);
            var newVerts = new List<Vector3>(verts.Length / 2);
            var accumNorms = new List<Vector3>(verts.Length / 2);
            var accumUvs = new List<Vector2>(verts.Length / 2);
            var counts = new List<int>(verts.Length / 2);
            int[] oldToNew = new int[verts.Length];

            Vector3 min = b.min;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 rel = verts[i] - min;
                var key = new Vector3Int(
                    Mathf.FloorToInt(rel.x / cellSize),
                    Mathf.FloorToInt(rel.y / cellSize),
                    Mathf.FloorToInt(rel.z / cellSize));

                if (!cellToNewIdx.TryGetValue(key, out int newIdx))
                {
                    newIdx = newVerts.Count;
                    cellToNewIdx[key] = newIdx;
                    newVerts.Add(verts[i]);
                    accumNorms.Add(hasNorms ? norms[i] : Vector3.up);
                    accumUvs.Add(hasUvs ? uvs[i] : Vector2.zero);
                    counts.Add(1);
                }
                else
                {
                    int c = counts[newIdx] + 1;
                    counts[newIdx] = c;
                    newVerts[newIdx] = ((newVerts[newIdx] * (c - 1)) + verts[i]) / c;
                    if (hasNorms) accumNorms[newIdx] += norms[i];
                    if (hasUvs) accumUvs[newIdx] += uvs[i];
                }
                oldToNew[i] = newIdx;
            }

            for (int i = 0; i < newVerts.Count; i++)
            {
                if (hasNorms && accumNorms[i].sqrMagnitude > 0.0001f)
                    accumNorms[i] = accumNorms[i].normalized;
                if (hasUvs && counts[i] > 1)
                    accumUvs[i] /= counts[i];
            }

            Mesh dst = new Mesh();
            dst.name = src.name + "_Decimated";
            if (newVerts.Count > 65000)
                dst.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            dst.SetVertices(newVerts);
            if (hasNorms) dst.SetNormals(accumNorms);
            if (hasUvs) dst.SetUVs(0, accumUvs);

            dst.subMeshCount = src.subMeshCount;
            for (int sm = 0; sm < src.subMeshCount; sm++)
            {
                int[] tris = src.GetTriangles(sm);
                var newTris = new List<int>(tris.Length);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    int a = oldToNew[tris[t]];
                    int bIdx = oldToNew[tris[t + 1]];
                    int cIdx = oldToNew[tris[t + 2]];
                    if (a == bIdx || bIdx == cIdx || a == cIdx) continue;
                    newTris.Add(a);
                    newTris.Add(bIdx);
                    newTris.Add(cIdx);
                }
                dst.SetTriangles(newTris, sm);
            }

            dst.RecalculateBounds();
            return dst;
        }

        private static string MakeSafeFileName(string s)
        {
            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
                s = s.Replace(c, '_');
            return s.Replace(" ", "_");
        }
    }
}
#endif
