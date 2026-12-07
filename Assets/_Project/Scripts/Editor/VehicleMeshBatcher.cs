using System.Collections.Generic;
using System.IO;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HillDrive.Editor
{
    /// <summary>
    /// Safely merges static non-wheel MeshRenderers per material on heavy vehicle prefabs
    /// (JimnyCar, G63Car, Showcase variants, and heavy Traffic_* prefabs) to slash mobile draw calls
    /// while keeping wheel pivots/meshes untouched for WheelVisualBinder and CarController.
    /// </summary>
    public static class VehicleMeshBatcher
    {
        private const string OutputRoot = "Assets/_Project/GeneratedMeshes";
        private const int MaxVertsPerChunk = 60000;

        [MenuItem("HillDrive/Optimize/Merge Static Vehicle Meshes")]
        public static void MergeTargetVehicles()
        {
            string[] targetPrefabs =
            {
                "Assets/Resources/Vehicles/JimnyCar.prefab",
                "Assets/Resources/Prefabs/Showcase/Showcase_JimnyCar.prefab",
                "Assets/Resources/Vehicles/G63Car.prefab",
                "Assets/Resources/Prefabs/Showcase/Showcase_G63Car.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_G63.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_Fortuner.prefab",
                "Assets/_Project/Prefabs/Environment/Traffic_Alto800.prefab"
            };

            int totalBefore = 0;
            int totalAfter = 0;
            foreach (string path in targetPrefabs)
            {
                if (!File.Exists(path)) continue;
                var (before, after) = BatchPrefab(path);
                totalBefore += before;
                totalAfter += after;
            }

            int trafficShadowOff = OptimizeTrafficShadows();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[HD/Opt] VehicleMeshBatcher complete: Renderers {totalBefore} -> {totalAfter}; Traffic small-part shadows disabled={trafficShadowOff}");
        }

        [MenuItem("HillDrive/Optimize/Batch Jimny Wheels")]
        public static void BatchJimnyWheels()
        {
            string[] jimnyPaths =
            {
                "Assets/Resources/Vehicles/JimnyCar.prefab",
                "Assets/Resources/Prefabs/Showcase/Showcase_JimnyCar.prefab"
            };
            string[] cornerNames = { "FL", "FR", "RL", "RR" };

            foreach (string prefabPath in jimnyPaths)
            {
                if (!File.Exists(prefabPath)) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
                if (root == null) continue;

                try
                {
                    Transform vm = root.transform.Find("VisualModel");
                    if (vm == null || vm.Find("_BatchedWheels") != null) continue;

                    MeshRenderer[] allMrs = vm.GetComponentsInChildren<MeshRenderer>(true);
                    HashSet<MeshRenderer> wheelMrs = CollectExcludedWheelRenderers(root, vm, allMrs);
                    if (wheelMrs.Count < 20) continue;

                    // Temporarily enable Read/Write on source model
                    var flipped = new List<(ModelImporter mi, bool prev)>();
                    var seenPaths = new HashSet<string>();
                    foreach (var mr in wheelMrs)
                    {
                        var mf = mr.GetComponent<MeshFilter>();
                        if (mf == null || mf.sharedMesh == null || mf.sharedMesh.isReadable) continue;
                        string ap = AssetDatabase.GetAssetPath(mf.sharedMesh);
                        if (string.IsNullOrEmpty(ap) || !seenPaths.Add(ap)) continue;
                        if (AssetImporter.GetAtPath(ap) is ModelImporter mi && !mi.isReadable)
                        {
                            flipped.Add((mi, mi.isReadable));
                            mi.isReadable = true;
                            mi.SaveAndReimport();
                        }
                    }

                    try
                    {
                        var buckets = new Dictionary<Material, List<CombineInstance>>[4];
                        for (int q = 0; q < 4; q++) buckets[q] = new Dictionary<Material, List<CombineInstance>>();

                        Matrix4x4 vmW2L = vm.worldToLocalMatrix;
                        var disabled = new List<MeshRenderer>();

                        foreach (var mr in wheelMrs)
                        {
                            if (!mr.enabled) continue;
                            var mf = mr.GetComponent<MeshFilter>();
                            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                            var mats = mr.sharedMaterials;
                            if (mats == null || mats.Length == 0) continue;

                            Vector3 lc = root.transform.InverseTransformPoint(mr.bounds.center);
                            int q = (lc.z >= 0f ? 0 : 2) + (lc.x >= 0f ? 1 : 0);
                            Matrix4x4 matLocal = vmW2L * mr.transform.localToWorldMatrix;

                            int subCount = Mathf.Min(mf.sharedMesh.subMeshCount, mats.Length);
                            for (int s = 0; s < subCount; s++)
                            {
                                if (mats[s] == null) continue;
                                if (!buckets[q].TryGetValue(mats[s], out var list))
                                {
                                    list = new List<CombineInstance>();
                                    buckets[q][mats[s]] = list;
                                }
                                list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = matLocal });
                            }
                            disabled.Add(mr);
                        }

                        string prefabName = Path.GetFileNameWithoutExtension(prefabPath);
                        string meshDir = $"{OutputRoot}/{prefabName}_Wheels";
                        EnsureFolderExists(meshDir);

                        var batchRoot = new GameObject("_BatchedWheels");
                        batchRoot.transform.SetParent(vm, false);
                        batchRoot.layer = vm.gameObject.layer;

                        int created = 0;
                        for (int q = 0; q < 4; q++)
                        {
                            int mIdx = 0;
                            foreach (var kvp in buckets[q])
                            {
                                var combined = new Mesh { name = $"Wheel_{cornerNames[q]}_{mIdx}", indexFormat = IndexFormat.UInt16 };
                                combined.CombineMeshes(kvp.Value.ToArray(), true, true, false);
                                combined.RecalculateBounds();
                                combined.UploadMeshData(true);

                                string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{meshDir}/{combined.name}.asset");
                                AssetDatabase.CreateAsset(combined, assetPath);

                                var go = new GameObject($"Wheel_{cornerNames[q]}_{mIdx++}");
                                go.transform.SetParent(batchRoot.transform, false);
                                go.layer = vm.gameObject.layer;
                                go.AddComponent<MeshFilter>().sharedMesh = combined;
                                var mr = go.AddComponent<MeshRenderer>();
                                mr.sharedMaterial = kvp.Key;
                                mr.shadowCastingMode = ShadowCastingMode.Off;
                                created++;
                            }
                        }

                        foreach (var mr in disabled) mr.enabled = false;
                        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                        Debug.Log($"[HD/Opt] Batched {prefabName} wheels: {disabled.Count} wheel MRs -> {created} combined wheel meshes");
                    }
                    finally
                    {
                        foreach (var (mi, prev) in flipped) { mi.isReadable = prev; mi.SaveAndReimport(); }
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static (int before, int after) BatchPrefab(string prefabPath)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return (0, 0);

            try
            {
                Transform vm = root.transform.Find("VisualModel");
                if (vm == null) vm = root.transform;

                MeshRenderer[] allMrs = vm.GetComponentsInChildren<MeshRenderer>(true);
                int beforeCount = allMrs.Length;

                // If already batched, skip
                if (vm.Find("_BatchedStaticMeshes") != null)
                {
                    return (beforeCount, beforeCount);
                }

                HashSet<MeshRenderer> excluded = CollectExcludedWheelRenderers(root, vm, allMrs);

                // Temporarily enable Read/Write on non-readable source models for Editor-only combining
                var flippedImporters = new List<(ModelImporter importer, bool prevReadable)>();
                var seenModelPaths = new HashSet<string>();
                foreach (MeshRenderer mr in allMrs)
                {
                    if (mr == null || excluded.Contains(mr)) continue;
                    MeshFilter mfCheck = mr.GetComponent<MeshFilter>();
                    if (mfCheck == null || mfCheck.sharedMesh == null || mfCheck.sharedMesh.isReadable) continue;
                    string assetPath = AssetDatabase.GetAssetPath(mfCheck.sharedMesh);
                    if (string.IsNullOrEmpty(assetPath) || !seenModelPaths.Add(assetPath)) continue;
                    if (AssetImporter.GetAtPath(assetPath) is ModelImporter mi && !mi.isReadable)
                    {
                        flippedImporters.Add((mi, mi.isReadable));
                        mi.isReadable = true;
                        mi.SaveAndReimport();
                    }
                }

                // Group CombineInstances by Material
                var byMaterial = new Dictionary<Material, List<(CombineInstance ci, ShadowCastingMode shadow, bool receiveShadows)>>();
                var toDisable = new List<MeshRenderer>();

                try
                {
                    Matrix4x4 vmWorldToLocal = vm.worldToLocalMatrix;

                    foreach (MeshRenderer mr in allMrs)
                    {
                        if (mr == null || excluded.Contains(mr)) continue;
                        if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;

                        MeshFilter mf = mr.GetComponent<MeshFilter>();
                        if (mf == null || mf.sharedMesh == null) continue;

                        Mesh mesh = mf.sharedMesh;
                        if (!mesh.isReadable) continue;

                        Material[] mats = mr.sharedMaterials;
                        if (mats == null || mats.Length == 0) continue;

                        int subCount = Mathf.Min(mesh.subMeshCount, mats.Length);
                        Matrix4x4 localMatrix = vmWorldToLocal * mr.transform.localToWorldMatrix;

                        bool batchedAny = false;
                        for (int s = 0; s < subCount; s++)
                        {
                            Material mat = mats[s];
                            if (mat == null) continue;

                            if (!byMaterial.TryGetValue(mat, out var list))
                            {
                                list = new List<(CombineInstance, ShadowCastingMode, bool)>();
                                byMaterial[mat] = list;
                            }

                            var ci = new CombineInstance
                            {
                                mesh = mesh,
                                subMeshIndex = s,
                                transform = localMatrix
                            };
                            list.Add((ci, mr.shadowCastingMode, mr.receiveShadows));
                            batchedAny = true;
                        }

                        if (batchedAny)
                        {
                            toDisable.Add(mr);
                        }
                    }

                    if (toDisable.Count < 8)
                    {
                        return (beforeCount, beforeCount);
                    }

                    string prefabName = Path.GetFileNameWithoutExtension(prefabPath);
                    string meshDir = $"{OutputRoot}/{prefabName}";
                    EnsureFolderExists(meshDir);

                    var batchRootGo = new GameObject("_BatchedStaticMeshes");
                    batchRootGo.transform.SetParent(vm, false);
                    batchRootGo.layer = vm.gameObject.layer;

                    int matIdx = 0;
                    foreach (var kvp in byMaterial)
                    {
                        Material mat = kvp.Key;
                        var items = kvp.Value;
                        if (items.Count == 0) continue;

                        // Split into chunks <= MaxVertsPerChunk so 16-bit index buffers work on mobile
                        var chunk = new List<CombineInstance>();
                        int chunkVerts = 0;
                        int chunkIdx = 0;
                        ShadowCastingMode shadowMode = items[0].shadow;
                        bool recvShadows = items[0].receiveShadows;

                        for (int i = 0; i < items.Count; i++)
                        {
                            int vCount = items[i].ci.mesh.vertexCount;
                            if (chunk.Count > 0 && chunkVerts + vCount > MaxVertsPerChunk)
                            {
                                SaveChunk(batchRootGo.transform, meshDir, mat, chunk, shadowMode, recvShadows, matIdx, chunkIdx++);
                                chunk.Clear();
                                chunkVerts = 0;
                            }
                            chunk.Add(items[i].ci);
                            chunkVerts += vCount;
                        }

                        if (chunk.Count > 0)
                        {
                            SaveChunk(batchRootGo.transform, meshDir, mat, chunk, shadowMode, recvShadows, matIdx, chunkIdx);
                        }
                        matIdx++;
                    }

                    // Disable original batched renderers (keep GameObjects/colliders intact)
                    foreach (MeshRenderer mr in toDisable)
                    {
                        mr.enabled = false;
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    int afterCount = vm.GetComponentsInChildren<MeshRenderer>(true).Length - toDisable.Count;
                    Debug.Log($"[HD/Opt] Batched {prefabName}: active/static MRs {beforeCount} -> {afterCount} (disabled {toDisable.Count} static MRs into {matIdx} material groups)");
                    return (beforeCount, afterCount);
                }
                finally
                {
                    foreach (var (mi, prev) in flippedImporters)
                    {
                        mi.isReadable = prev;
                        mi.SaveAndReimport();
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SaveChunk(
            Transform parent,
            string meshDir,
            Material mat,
            List<CombineInstance> chunk,
            ShadowCastingMode shadowMode,
            bool receiveShadows,
            int matIdx,
            int chunkIdx)
        {
            var combined = new Mesh
            {
                name = $"Batch_{matIdx}_{chunkIdx}_{SanitizeName(mat.name)}",
                indexFormat = IndexFormat.UInt16
            };
            combined.CombineMeshes(chunk.ToArray(), true, true, false);
            combined.RecalculateBounds();
            combined.UploadMeshData(true);

            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{meshDir}/{combined.name}.asset");
            AssetDatabase.CreateAsset(combined, assetPath);

            var go = new GameObject(combined.name);
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = combined;

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadowMode;
            mr.receiveShadows = receiveShadows;
        }

        private static HashSet<MeshRenderer> CollectExcludedWheelRenderers(GameObject root, Transform vm, MeshRenderer[] allMrs)
        {
            var excluded = new HashSet<MeshRenderer>();

            // 1. Exclude anything already referenced by CarController wheel visuals
            var cc = root.GetComponent<CarController>();
            if (cc != null)
            {
                AddChildRenderers(cc.FrontLeft.visualTransform, excluded);
                AddChildRenderers(cc.FrontRight.visualTransform, excluded);
                AddChildRenderers(cc.RearLeft.visualTransform, excluded);
                AddChildRenderers(cc.RearRight.visualTransform, excluded);
            }

            // 2. Exclude anything under WheelVisuals_Bound / WheelPivot_* / WC_*
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Contains("WheelPivot") || t.name.Contains("WheelVisuals") || t.name.StartsWith("WC_"))
                {
                    AddChildRenderers(t, excluded);
                }
            }

            // 3. Exclude explicit wheel-named renderers (matching WheelVisualBinder)
            var namedCandidates = new List<MeshRenderer>();
            foreach (MeshRenderer mr in allMrs)
            {
                if (mr == null) continue;
                string n = mr.name.ToLowerInvariant();
                if (n.Contains("spare") || n.Contains("steering") || n.Contains("volante") || n.Contains("movsteer")) continue;
                if (n.Contains("wheel") || n.Contains("tyre") || n.Contains("tire") || n.Contains("rim") || n.Contains("roda") || n.Contains("ruot"))
                {
                    if (mr.bounds.size.x < 0.85f && mr.bounds.size.z < 1.15f && mr.bounds.size.y < 1.15f)
                    {
                        namedCandidates.Add(mr);
                        excluded.Add(mr);
                    }
                }
            }

            // 4. Fallback geometric wheel cluster exclusion (matching WheelVisualBinder)
            if (namedCandidates.Count < 4)
            {
                foreach (MeshRenderer mr in allMrs)
                {
                    if (mr == null || excluded.Contains(mr)) continue;
                    string n = mr.name.ToLowerInvariant();
                    if (n.Contains("door") || n.Contains("mirror") || n.Contains("light") || n.Contains("glass") ||
                        n.Contains("seat") || n.Contains("bumper") || n.Contains("bonnet") || n.Contains("boot") ||
                        n.Contains("steering") || n.Contains("volante") || n.Contains("spare") || n.Contains("exhaust") ||
                        n.Contains("estribo") || n.Contains("chassis") || n.Contains("body"))
                        continue;

                    Bounds b = mr.bounds;
                    Vector3 localCenter = root.transform.InverseTransformPoint(b.center);
                    if (b.size.x < 0.70f && b.size.y < 1.05f && b.size.z < 1.05f &&
                        localCenter.y > 0.05f && localCenter.y < 0.82f &&
                        Mathf.Abs(localCenter.x) > 0.42f && Mathf.Abs(localCenter.z) > 0.65f)
                    {
                        excluded.Add(mr);
                    }
                }
            }

            return excluded;
        }

        private static void AddChildRenderers(Transform t, HashSet<MeshRenderer> set)
        {
            if (t == null) return;
            foreach (var mr in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr != null) set.Add(mr);
            }
        }

        private static int OptimizeTrafficShadows()
        {
            int disabledCount = 0;
            string[] guids = AssetDatabase.FindAssets("Traffic_ t:Prefab", new[] { "Assets/_Project/Prefabs/Environment" });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (path.EndsWith("Traffic_Creta.prefab")) continue;

                GameObject go = PrefabUtility.LoadPrefabContents(path);
                if (go == null) continue;

                bool changed = false;
                try
                {
                    foreach (MeshRenderer mr in go.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (!mr.enabled || mr.shadowCastingMode == ShadowCastingMode.Off) continue;
                        // Keep shadow casting only on large main-body shells (>= 1.5m bounds)
                        if (mr.bounds.size.magnitude < 1.5f)
                        {
                            mr.shadowCastingMode = ShadowCastingMode.Off;
                            disabledCount++;
                            changed = true;
                        }
                    }

                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(go, path);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(go);
                }
            }
            return disabledCount;
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static string SanitizeName(string raw)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                raw = raw.Replace(c, '_');
            return raw.Replace(' ', '_');
        }
    }
}

