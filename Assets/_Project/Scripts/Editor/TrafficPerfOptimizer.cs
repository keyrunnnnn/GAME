#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HillDrive.Editor
{
    /// <summary>
    /// Optimizes all Traffic_*.prefab vehicles under Assets/_Project/Prefabs/Environment/
    /// into single-MR 2-level LODGroup meshes (LOD0 <= 12,000 tris, LOD1 <= 4,000 tris, cull @ 10%).
    /// Preserves all root components, colliders, lights, and head/tail light indicators.
    /// </summary>
    public static class TrafficPerfOptimizer
    {
        private const string OutRoot = "Assets/_Project/GeneratedMeshes/TrafficLods";

        [MenuItem("HillDrive/Optimization/Optimize All Traffic Prefabs (<15k tris)")]
        public static void OptimizeAllTrafficMenu()
        {
            Debug.Log(OptimizeAllTraffic(12000, 3800));
        }

        public static string OptimizeAllTraffic(int lod0Target, int lod1Target)
        {
            if (!Directory.Exists(OutRoot)) Directory.CreateDirectory(OutRoot);

            var sb = new StringBuilder();
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Environment" });
            Array.Sort(guids, (a, b) => string.CompareOrdinal(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b)));

            int count = 0;
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (!fileName.StartsWith("Traffic_", StringComparison.OrdinalIgnoreCase)) continue;
                sb.AppendLine(OptimizeSingleTraffic(path, lod0Target, lod1Target));
                count++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"Optimized {count} Traffic prefabs:\n{sb}";
        }

        public static string OptimizeSingleTraffic(string prefabPath, int lod0Target, int lod1Target)
        {
            if (!Directory.Exists(OutRoot)) Directory.CreateDirectory(OutRoot);
            string name = Path.GetFileNameWithoutExtension(prefabPath);

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return $"{name}: ERROR loading prefab";

            var flipped = new List<(ModelImporter mi, bool prev)>();
            int beforeTris = 0, beforeMrs = 0;
            int afterLod0Tris = 0, afterLod1Tris = 0;

            try
            {
                var allMrs = new List<MeshRenderer>();
                foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr == null || !mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                    var mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    beforeMrs++;
                    beforeTris += mf.sharedMesh.triangles.Length / 3;
                    allMrs.Add(mr);
                }

                if (allMrs.Count == 0)
                    return $"{name}: skipped (0 active MeshRenderers)";

                // Temporarily enable Read/Write on source meshes
                EnableReadWrite(allMrs, flipped);

                // Combine all active renderers into root local space by Material
                Matrix4x4 rootW2L = root.transform.worldToLocalMatrix;
                var (combined, mats) = CombineByMaterial(allMrs, rootW2L, $"{name}_Combined");

                Mesh lod0 = DecimateToTarget(combined, lod0Target);
                Mesh lod1 = DecimateToTarget(combined, lod1Target);
                lod0.name = $"{name}_LOD0";
                lod1.name = $"{name}_LOD1";

                afterLod0Tris = lod0.triangles.Length / 3;
                afterLod1Tris = lod1.triangles.Length / 3;

                Mesh savedLod0 = SaveMesh(lod0, $"{OutRoot}/{name}_LOD0.asset", ModelImporterMeshCompression.Medium);
                Mesh savedLod1 = SaveMesh(lod1, $"{OutRoot}/{name}_LOD1.asset", ModelImporterMeshCompression.High);
                UnityEngine.Object.DestroyImmediate(combined);

                // Remove old MeshRenderers/MeshFilters (and empty pure-visual child trees while preserving Colliders & Lights!)
                foreach (var mr in allMrs)
                {
                    if (mr == null) continue;
                    var mf = mr.GetComponent<MeshFilter>();
                    UnityEngine.Object.DestroyImmediate(mr);
                    if (mf != null) UnityEngine.Object.DestroyImmediate(mf);
                }

                // Prune inactive/empty visual child GameObjects that have no Collider, Light, AudioSource, or MonoBehaviour
                PruneEmptyVisualChildren(root.transform);

                // Remove any existing LODGroup
                foreach (var oldLg in root.GetComponentsInChildren<LODGroup>(true))
                    UnityEngine.Object.DestroyImmediate(oldLg);

                // Create clean TrafficVisuals container with LOD0 and LOD1
                var container = new GameObject("TrafficVisuals_LOD");
                container.transform.SetParent(root.transform, false);

                var go0 = new GameObject("Body_LOD0");
                go0.transform.SetParent(container.transform, false);
                go0.AddComponent<MeshFilter>().sharedMesh = savedLod0;
                var mr0 = go0.AddComponent<MeshRenderer>();
                mr0.sharedMaterials = mats;

                var go1 = new GameObject("Body_LOD1");
                go1.transform.SetParent(container.transform, false);
                go1.AddComponent<MeshFilter>().sharedMesh = savedLod1;
                var mr1 = go1.AddComponent<MeshRenderer>();
                mr1.sharedMaterials = mats;

                var lg = root.AddComponent<LODGroup>();
                lg.SetLODs(new[]
                {
                    new LOD(0.30f, new Renderer[] { mr0 }),
                    new LOD(0.10f, new Renderer[] { mr1 })
                });
                lg.RecalculateBounds();

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
                RestoreReadWrite(flipped);
            }

            return $"{name,-22} | Tris: {beforeTris,9:N0} -> {afterLod0Tris,6:N0} (LOD1={afterLod1Tris,5:N0}) | MRs: {beforeMrs,4} -> 1 (LOD0) | LODGroup=2+Cull10%";
        }

        private static bool PruneEmptyVisualChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var ch = t.GetChild(i);
                if (PruneEmptyVisualChildren(ch))
                    UnityEngine.Object.DestroyImmediate(ch.gameObject);
            }

            if (t.parent == null) return false; // never delete root
            if (t.childCount > 0) return false;
            // Keep if it has any component other than Transform (e.g. Collider, Light, AudioSource, MonoBehaviour, MeshRenderer)
            var comps = t.GetComponents<Component>();
            return comps.Length <= 1;
        }

        private static (Mesh mesh, Material[] mats) CombineByMaterial(List<MeshRenderer> renderers, Matrix4x4 rootW2L, string meshName)
        {
            var matToCombines = new Dictionary<Material, List<CombineInstance>>();
            var matOrder = new List<Material>();
            var flippedTemps = new List<Mesh>();

            foreach (var mr in renderers)
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Mesh src = mf.sharedMesh;
                Material[] mats = mr.sharedMaterials;
                Matrix4x4 mtx = rootW2L * mr.transform.localToWorldMatrix;
                Mesh useMesh = src;

                if (mtx.determinant < 0f)
                {
                    var copy = UnityEngine.Object.Instantiate(src);
                    for (int s = 0; s < copy.subMeshCount; s++)
                    {
                        var tris = copy.GetTriangles(s);
                        for (int t = 0; t < tris.Length; t += 3)
                        {
                            int tmp = tris[t + 1]; tris[t + 1] = tris[t + 2]; tris[t + 2] = tmp;
                        }
                        copy.SetTriangles(tris, s);
                    }
                    flippedTemps.Add(copy);
                    useMesh = copy;
                }

                int subCount = Mathf.Min(useMesh.subMeshCount, mats != null ? mats.Length : 0);
                for (int s = 0; s < subCount; s++)
                {
                    Material mat = mats[s];
                    if (mat == null) continue;
                    if (!matToCombines.TryGetValue(mat, out var list))
                    {
                        list = new List<CombineInstance>();
                        matToCombines[mat] = list;
                        matOrder.Add(mat);
                    }
                    list.Add(new CombineInstance { mesh = useMesh, subMeshIndex = s, transform = mtx });
                }
            }

            var subMeshes = new List<CombineInstance>(matOrder.Count);
            var tempMeshes = new List<Mesh>(matOrder.Count);
            foreach (var mat in matOrder)
            {
                var m = new Mesh { indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(matToCombines[mat].ToArray(), true, true);
                tempMeshes.Add(m);
                subMeshes.Add(new CombineInstance { mesh = m, subMeshIndex = 0, transform = Matrix4x4.identity });
            }

            var finalMesh = new Mesh { name = meshName, indexFormat = IndexFormat.UInt32 };
            finalMesh.CombineMeshes(subMeshes.ToArray(), false, false);
            finalMesh.RecalculateBounds();

            foreach (var tm in tempMeshes) UnityEngine.Object.DestroyImmediate(tm);
            foreach (var ft in flippedTemps) UnityEngine.Object.DestroyImmediate(ft);
            return (finalMesh, matOrder.ToArray());
        }

        private static Mesh DecimateToTarget(Mesh src, int maxTris)
        {
            int curTris = src.triangles.Length / 3;
            if (curTris <= maxTris)
            {
                var copy = UnityEngine.Object.Instantiate(src);
                copy.name = src.name;
                return copy;
            }

            int lo = 10, hi = 140;
            Mesh best = null;
            for (int iter = 0; iter < 8; iter++)
            {
                int mid = (lo + hi) / 2;
                Mesh cand = ClusterDecimate(src, mid);
                int t = cand.triangles.Length / 3;
                if (t <= maxTris)
                {
                    if (best != null) UnityEngine.Object.DestroyImmediate(best);
                    best = cand;
                    lo = mid + 1;
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(cand);
                    hi = mid - 1;
                }
            }
            return best ?? ClusterDecimate(src, 10);
        }

        private static Mesh ClusterDecimate(Mesh src, int gridRes)
        {
            Vector3[] verts = src.vertices;
            Vector3[] norms = src.normals;
            Vector2[] uvs = src.uv;
            bool hasNorms = norms != null && norms.Length == verts.Length;
            bool hasUvs = uvs != null && uvs.Length == verts.Length;

            Bounds b = src.bounds;
            float maxDim = Mathf.Max(0.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            float cellSize = maxDim / Mathf.Max(8, gridRes);

            var cellToNew = new Dictionary<Vector3Int, int>(verts.Length / 2);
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

                if (!cellToNew.TryGetValue(key, out int idx))
                {
                    idx = newVerts.Count;
                    cellToNew[key] = idx;
                    newVerts.Add(verts[i]);
                    accumNorms.Add(hasNorms ? norms[i] : Vector3.up);
                    accumUvs.Add(hasUvs ? uvs[i] : Vector2.zero);
                    counts.Add(1);
                }
                else
                {
                    int c = counts[idx] + 1;
                    counts[idx] = c;
                    newVerts[idx] = ((newVerts[idx] * (c - 1)) + verts[i]) / c;
                    if (hasNorms) accumNorms[idx] += norms[i];
                    if (hasUvs) accumUvs[idx] += uvs[i];
                }
                oldToNew[i] = idx;
            }

            for (int i = 0; i < newVerts.Count; i++)
            {
                if (hasNorms && accumNorms[i].sqrMagnitude > 0.0001f) accumNorms[i] = accumNorms[i].normalized;
                if (hasUvs && counts[i] > 1) accumUvs[i] /= counts[i];
            }

            var dst = new Mesh
            {
                name = src.name,
                indexFormat = newVerts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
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
                    newTris.Add(a); newTris.Add(bIdx); newTris.Add(cIdx);
                }
                dst.SetTriangles(newTris, sm);
            }

            dst.RecalculateBounds();
            if (!hasNorms) dst.RecalculateNormals();
            return dst;
        }

        private static Mesh SaveMesh(Mesh mesh, string assetPath, ModelImporterMeshCompression compression)
        {
            MeshUtility.SetMeshCompression(mesh, compression);
            AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(mesh, assetPath);
            return AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        }

        private static void EnableReadWrite(List<MeshRenderer> mrs, List<(ModelImporter mi, bool prev)> flipped)
        {
            var seen = new HashSet<string>();
            foreach (var mr in mrs)
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.isReadable) continue;
                string ap = AssetDatabase.GetAssetPath(mf.sharedMesh);
                if (string.IsNullOrEmpty(ap) || !seen.Add(ap)) continue;
                if (AssetImporter.GetAtPath(ap) is ModelImporter mi && !mi.isReadable)
                {
                    flipped.Add((mi, mi.isReadable));
                    mi.isReadable = true;
                    mi.SaveAndReimport();
                }
            }
        }

        private static void RestoreReadWrite(List<(ModelImporter mi, bool prev)> flipped)
        {
            foreach (var (mi, prev) in flipped)
            {
                if (mi != null && mi.isReadable != prev)
                {
                    mi.isReadable = prev;
                    mi.SaveAndReimport();
                }
            }
        }
    }
}
#endif
