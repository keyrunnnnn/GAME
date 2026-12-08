using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HillDrive.Editor
{
    /// <summary>
    /// PERF-001 Vehicle Performance Optimizer:
    /// Batches wheel quadrants (1 multi-submesh MR per wheel = 4 wheel MRs total),
    /// keeps light meshes separate for CarLightsController, merges static body meshes
    /// into 1 multi-submesh MR per LOD (preserving every unique Material for CarCustomizationApplier),
    /// binary-search decimates to exact mobile triangle budgets (LOD0/LOD1/LOD2), and configures LODGroup.
    /// Raw source FBX/OBJ/GLB/DAE models under Assets/_Project/Models/ are never modified or deleted.
    /// </summary>
    public static class VehiclePerfOptimizer
    {
        private const string OutRoot = "Assets/_Project/GeneratedMeshes/Perf001";

        public static string OptimizeVehicle(string carId, int bodyLod0Target, int bodyLod1Target, int bodyLod2Target, int wheelTargetEach)
        {
            string prefabPath = $"Assets/Resources/Vehicles/{carId}.prefab";
            var origPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (origPrefab == null) return $"ERROR: Prefab not found at {prefabPath}";

            var before = _PerfBaseline.MeasurePrefab(origPrefab);
            string outDir = $"{OutRoot}/{carId}";
            Directory.CreateDirectory(outDir);

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return $"ERROR: Failed to load prefab contents {prefabPath}";

            var flippedImporters = new List<(ModelImporter mi, bool prevReadable)>();
            try
            {
                var car = root.GetComponent<CarController>();
                Transform vm = root.transform.Find("VisualModel");
                bool isTharNative = (carId == "TharCar" || vm == null);
                Transform searchRoot = isTharNative ? root.transform : vm;

                var allMrs = new List<MeshRenderer>();
                foreach (var mr in searchRoot.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr == null || !mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                    var mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    string n = mr.name.ToLowerInvariant();
                    if (n.Contains("shadow") || n.Contains("plate")) continue;
                    allMrs.Add(mr);
                }

                // Ensure readable source meshes temporarily
                EnableReadWriteTemporarily(allMrs, flippedImporters);

                // 1. Identify separate Light renderers to preserve for CarLightsController
                var lightSet = CollectLightRenderers(root, allMrs);

                // 2. Identify 4 wheel quadrants
                var wheelBuckets = CollectWheelQuadrants(root, car, allMrs, lightSet, isTharNative);
                var allWheelMrs = new HashSet<MeshRenderer>();
                for (int q = 0; q < 4; q++)
                    foreach (var mr in wheelBuckets[q]) allWheelMrs.Add(mr);

                bool all4WheelsFound = wheelBuckets[0].Count > 0 && wheelBuckets[1].Count > 0 &&
                                       wheelBuckets[2].Count > 0 && wheelBuckets[3].Count > 0;
                if (!all4WheelsFound)
                    return $"STOP_FAILURE ({carId}): Could not classify all 4 wheel quadrants ({wheelBuckets[0].Count},{wheelBuckets[1].Count},{wheelBuckets[2].Count},{wheelBuckets[3].Count}). Aborting without modifying prefab.";

                // 3. Collect static body renderers (everything active in searchRoot except wheels & lights)
                var bodyMrs = new List<MeshRenderer>();
                foreach (var mr in allMrs)
                {
                    if (!allWheelMrs.Contains(mr) && !lightSet.Contains(mr))
                        bodyMrs.Add(mr);
                }

                // Build a clean container under VisualModel (or root for TharCar)
                if (vm == null)
                {
                    var vmGo = new GameObject("VisualModel");
                    vmGo.transform.SetParent(root.transform, false);
                    vm = vmGo.transform;
                }

                Matrix4x4 rootW2L = root.transform.worldToLocalMatrix;
                Matrix4x4 vmW2L = vm.worldToLocalMatrix;

                // 4. Build 4 single-MR multi-submesh wheels centered at their exact local wheel center
                string[] corners = { "FL", "FR", "RL", "RR" };
                var newWheelRenderers = new List<Renderer>(4);
                var newWheelTransforms = new Transform[4];

                for (int q = 0; q < 4; q++)
                {
                    Bounds wb = ComputeLocalBoundsOfList(root.transform, wheelBuckets[q]);
                    Vector3 wheelCenterInRoot = wb.center;
                    Vector3 wheelCenterInVm = vm.InverseTransformPoint(root.transform.TransformPoint(wheelCenterInRoot));

                    // Combine into local wheel space centered at wheelCenterInRoot
                    Matrix4x4 wheelWorldToLocal = Matrix4x4.TRS(root.transform.TransformPoint(wheelCenterInRoot), root.transform.rotation, Vector3.one).inverse;
                    var (combinedWheel, wheelMats) = CombineByMaterial(wheelBuckets[q], wheelWorldToLocal, $"{carId}_Wheel_{corners[q]}");
                    Mesh decWheel = DecimateToTarget(combinedWheel, wheelTargetEach, preserveExactBounds: false);
                    decWheel.name = $"{carId}_Wheel_{corners[q]}_LOD0";

                    string wPath = $"{outDir}/{carId}_Wheel_{corners[q]}.asset";
                    Mesh savedWheel = SaveMeshAsset(decWheel, wPath, ModelImporterMeshCompression.Off);

                    var wGo = new GameObject($"Wheel_{corners[q]}");
                    wGo.transform.SetParent(vm, false);
                    wGo.transform.localPosition = wheelCenterInVm;
                    wGo.transform.localRotation = Quaternion.identity;
                    wGo.transform.localScale = Vector3.one;
                    var wMf = wGo.AddComponent<MeshFilter>();
                    wMf.sharedMesh = savedWheel;
                    var wMr = wGo.AddComponent<MeshRenderer>();
                    wMr.sharedMaterials = wheelMats;

                    newWheelRenderers.Add(wMr);
                    newWheelTransforms[q] = wGo.transform;
                }

                // 5. Combine & decimate static Body into 3 LOD meshes (Body_LOD0, Body_LOD1, Body_LOD2)
                var (combinedBody, bodyMats) = CombineByMaterial(bodyMrs, vmW2L, $"{carId}_Body");
                Mesh bodyLod0 = DecimateToTarget(combinedBody, bodyLod0Target, preserveExactBounds: true);
                Mesh bodyLod1 = DecimateToTarget(combinedBody, bodyLod1Target, preserveExactBounds: false);
                Mesh bodyLod2 = DecimateToTarget(combinedBody, bodyLod2Target, preserveExactBounds: false);

                bodyLod0.name = $"{carId}_Body_LOD0";
                bodyLod1.name = $"{carId}_Body_LOD1";
                bodyLod2.name = $"{carId}_Body_LOD2";

                Mesh savedLod0 = SaveMeshAsset(bodyLod0, $"{outDir}/{carId}_Body_LOD0.asset", ModelImporterMeshCompression.Off);
                Mesh savedLod1 = SaveMeshAsset(bodyLod1, $"{outDir}/{carId}_Body_LOD1.asset", ModelImporterMeshCompression.Medium);
                Mesh savedLod2 = SaveMeshAsset(bodyLod2, $"{outDir}/{carId}_Body_LOD2.asset", ModelImporterMeshCompression.Medium);

                var lod0Mr = CreateChildMeshObj(vm, "Body_LOD0", savedLod0, bodyMats);
                var lod1Mr = CreateChildMeshObj(vm, "Body_LOD1", savedLod1, bodyMats);
                var lod2Mr = CreateChildMeshObj(vm, "Body_LOD2", savedLod2, bodyMats);

                // 6. Preserve Light meshes cleanly (group into <= 4 named light children: Headlights, BrakeLights, ReverseLights, OtherLights)
                var preservedLightMrs = BuildPreservedLightChildren(root, vm, vmW2L, lightSet, carId, outDir);

                // 7. Clean up old high-poly raw visual children (while keeping our new optimized nodes + non-visual gameplay components!)
                var keepSet = new HashSet<Transform> { vm, lod0Mr.transform, lod1Mr.transform, lod2Mr.transform };
                foreach (var wt in newWheelTransforms) keepSet.Add(wt);
                foreach (var lr in preservedLightMrs) keepSet.Add(lr.transform);

                // Delete all old children of VisualModel that are not in keepSet
                var toDelete = new List<GameObject>();
                foreach (Transform ch in vm)
                {
                    if (!keepSet.Contains(ch))
                        toDelete.Add(ch.gameObject);
                }
                if (isTharNative)
                {
                    // On TharCar, also clean old native visual meshes on root (keep WheelColliders, Audio, Lights, Headlight beams, VisualModel)
                    foreach (var mr in allMrs)
                    {
                        if (mr != null && !keepSet.Contains(mr.transform) && !mr.transform.IsChildOf(vm))
                        {
                            // Only destroy mesh components so we never destroy colliders/lights/audio on shared objects
                            var mf = mr.GetComponent<MeshFilter>();
                            UnityEngine.Object.DestroyImmediate(mr);
                            if (mf != null) UnityEngine.Object.DestroyImmediate(mf);
                        }
                    }
                    // Bind native WheelVisuals on TharCar directly to our 4 clean Wheel_* transforms
                    if (car != null)
                        car.BindWheelVisuals(newWheelTransforms[0], newWheelTransforms[1], newWheelTransforms[2], newWheelTransforms[3]);
                }
                foreach (var go in toDelete)
                    UnityEngine.Object.DestroyImmediate(go);

                // Reset WheelVisualBinder serialized bound state so it cleanly binds our 4 new Wheel_* pivots
                var wvb = root.GetComponent<WheelVisualBinder>();
                if (wvb != null)
                {
                    var wSo = new SerializedObject(wvb);
                    wSo.FindProperty("isBound").boolValue = false;
                    wSo.FindProperty("hasFusedWheels").boolValue = false;
                    wSo.ApplyModifiedPropertiesWithoutUndo();
                }

                // 8. Configure LODGroup on root (LOD0: 100%..35%, LOD1: 35%..15%, LOD2: 15%..3%)
                foreach (var existingLg in root.GetComponentsInChildren<LODGroup>(true))
                    UnityEngine.Object.DestroyImmediate(existingLg);

                var lg = root.AddComponent<LODGroup>();
                var rLod0 = new List<Renderer> { lod0Mr };
                var rLod1 = new List<Renderer> { lod1Mr };
                var rLod2 = new List<Renderer> { lod2Mr };
                rLod0.AddRange(newWheelRenderers); rLod0.AddRange(preservedLightMrs);
                rLod1.AddRange(newWheelRenderers); rLod1.AddRange(preservedLightMrs);
                rLod2.AddRange(newWheelRenderers); rLod2.AddRange(preservedLightMrs);

                lg.SetLODs(new[]
                {
                    new LOD(0.35f, rLod0.ToArray()),
                    new LOD(0.15f, rLod1.ToArray()),
                    new LOD(0.03f, rLod2.ToArray())
                });
                lg.RecalculateBounds();

                // Save prefab in-place
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
                RestoreReadWrite(flippedImporters);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Verify immediately after save
            var updatedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var after = _PerfBaseline.MeasurePrefab(updatedPrefab);
            float plateDelta = Vector3.Distance(before.frontPlateLocalPos, after.frontPlateLocalPos);

            return $"OPTIMIZED {carId}:\n" +
                   $"  Tris (LOD0):  {before.lod0Triangles:N0} -> {after.lod0Triangles:N0} (total all-LODs={after.totalTriangles:N0})\n" +
                   $"  MRs (LOD0):   {before.lod0MeshRendererCount} -> {after.lod0MeshRendererCount} (total all-LODs={after.meshRendererCount})\n" +
                   $"  Materials:    {before.uniqueMaterialCount} -> {after.uniqueMaterialCount}\n" +
                   $"  Wheel MRs:    {before.wheelRendererCount} -> {after.wheelRendererCount} | bound={after.wheelBinderBoundInPlay} ({after.wheelBinderNotes})\n" +
                   $"  LODGroup:     {after.hasLodGroup} ({after.lodCount} levels) | PoA={after.audioPlayOnAwakeCount} | PlateDelta={plateDelta:F4}m";
        }

        private static MeshRenderer CreateChildMeshObj(Transform parent, string name, Mesh mesh, Material[] mats)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            return mr;
        }

        private static HashSet<MeshRenderer> CollectLightRenderers(GameObject root, List<MeshRenderer> allMrs)
        {
            var set = new HashSet<MeshRenderer>();
            var lc = root.GetComponent<CarLightsController>();
            if (lc != null)
            {
                var so = new SerializedObject(lc);
                foreach (var field in new[] { "headlightRenderers", "brakeLightRenderers", "reverseLightRenderers" })
                {
                    var prop = so.FindProperty(field);
                    if (prop == null) continue;
                    for (int i = 0; i < prop.arraySize; i++)
                    {
                        var r = prop.GetArrayElementAtIndex(i).objectReferenceValue as MeshRenderer;
                        if (r != null && r.enabled) set.Add(r);
                    }
                }
            }

            foreach (var mr in allMrs)
            {
                string n = mr.name.ToLowerInvariant();
                string mn = "";
                if (mr.sharedMaterials != null)
                    foreach (var m in mr.sharedMaterials) if (m != null) mn += " " + m.name.ToLowerInvariant();

                if (n.Contains("headlight") || n.Contains("brakelight") || n.Contains("taillight") || n.Contains("reverselight") ||
                    n.Contains("tharlights") || mn.Contains("headlight") || mn.Contains("tharlights") ||
                    mn.Contains("lights_plass") || mn.Contains("taillight") || mn.Contains("brakelight") ||
                    mn.Contains("breaklight") || mn.Contains("front light") || mn.Contains("rear light"))
                {
                    set.Add(mr);
                }
            }
            return set;
        }

        private static List<Renderer> BuildPreservedLightChildren(GameObject root, Transform vm, Matrix4x4 vmW2L, HashSet<MeshRenderer> lightSet, string carId, string outDir)
        {
            var headList = new List<MeshRenderer>();
            var brakeList = new List<MeshRenderer>();
            var revList = new List<MeshRenderer>();

            var lc = root.GetComponent<CarLightsController>();
            var lcHeadOrig = new HashSet<MeshRenderer>();
            var lcBrakeOrig = new HashSet<MeshRenderer>();
            var lcRevOrig = new HashSet<MeshRenderer>();
            if (lc != null)
            {
                var so = new SerializedObject(lc);
                CollectPropSet(so.FindProperty("headlightRenderers"), lcHeadOrig);
                CollectPropSet(so.FindProperty("brakeLightRenderers"), lcBrakeOrig);
                CollectPropSet(so.FindProperty("reverseLightRenderers"), lcRevOrig);
            }

            foreach (var mr in lightSet)
            {
                string s = mr.name.ToLowerInvariant();
                if (mr.sharedMaterials != null)
                    foreach (var m in mr.sharedMaterials) if (m != null) s += " " + m.name.ToLowerInvariant();

                if (lcRevOrig.Contains(mr) || s.Contains("reverse") || s.Contains("revlight") || s.Contains("backup"))
                    revList.Add(mr);
                else if (lcBrakeOrig.Contains(mr) || s.Contains("brake") || s.Contains("breaklight") || s.Contains("tail") || s.Contains("rear light"))
                    brakeList.Add(mr);
                else
                    headList.Add(mr);
            }

            var result = new List<Renderer>();
            Renderer headMr = null, brakeMr = null, revMr = null;

            if (headList.Count > 0)
            {
                var (m, mats) = CombineByMaterial(headList, vmW2L, $"{carId}_Headlights");
                m = DecimateToTarget(m, 1500, false);
                var saved = SaveMeshAsset(m, $"{outDir}/{carId}_Headlights.asset", ModelImporterMeshCompression.Off);
                headMr = CreateChildMeshObj(vm, "Headlight_Lenses", saved, mats);
                result.Add(headMr);
            }
            if (brakeList.Count > 0)
            {
                var (m, mats) = CombineByMaterial(brakeList, vmW2L, $"{carId}_BrakeLights");
                m = DecimateToTarget(m, 1500, false);
                var saved = SaveMeshAsset(m, $"{outDir}/{carId}_BrakeLights.asset", ModelImporterMeshCompression.Off);
                brakeMr = CreateChildMeshObj(vm, "BrakeLight_Lenses", saved, mats);
                result.Add(brakeMr);
            }
            if (revList.Count > 0)
            {
                var (m, mats) = CombineByMaterial(revList, vmW2L, $"{carId}_ReverseLights");
                m = DecimateToTarget(m, 800, false);
                var saved = SaveMeshAsset(m, $"{outDir}/{carId}_ReverseLights.asset", ModelImporterMeshCompression.Off);
                revMr = CreateChildMeshObj(vm, "ReverseLight_Lenses", saved, mats);
                result.Add(revMr);
            }

            // Rewire CarLightsController serialized references cleanly if present
            if (lc != null)
            {
                var so = new SerializedObject(lc);
                AssignSingleOrEmpty(so.FindProperty("headlightRenderers"), headMr);
                AssignSingleOrEmpty(so.FindProperty("brakeLightRenderers"), brakeMr);
                AssignSingleOrEmpty(so.FindProperty("reverseLightRenderers"), revMr);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return result;
        }

        private static void CollectPropSet(SerializedProperty prop, HashSet<MeshRenderer> dst)
        {
            if (prop == null) return;
            for (int i = 0; i < prop.arraySize; i++)
            {
                var r = prop.GetArrayElementAtIndex(i).objectReferenceValue as MeshRenderer;
                if (r != null) dst.Add(r);
            }
        }

        private static void AssignSingleOrEmpty(SerializedProperty prop, Renderer r)
        {
            if (prop == null) return;
            if (r != null)
            {
                prop.arraySize = 1;
                prop.GetArrayElementAtIndex(0).objectReferenceValue = r;
            }
            else
            {
                prop.arraySize = 0;
            }
        }

        private static List<MeshRenderer>[] CollectWheelQuadrants(GameObject root, CarController car, List<MeshRenderer> allMrs, HashSet<MeshRenderer> lightSet, bool isTharNative)
        {
            var buckets = new List<MeshRenderer>[4];
            for (int q = 0; q < 4; q++) buckets[q] = new List<MeshRenderer>();

            if (isTharNative && car != null && car.FrontLeft.visualTransform != null)
            {
                Transform[] wts = { car.FrontLeft.visualTransform, car.FrontRight.visualTransform, car.RearLeft.visualTransform, car.RearRight.visualTransform };
                for (int q = 0; q < 4; q++)
                {
                    if (wts[q] == null) continue;
                    foreach (var mr in wts[q].GetComponentsInChildren<MeshRenderer>(true))
                        if (mr.enabled && mr.GetComponent<MeshFilter>()?.sharedMesh != null) buckets[q].Add(mr);
                }
                return buckets;
            }

            float midZ = 0f;
            if (car != null && car.FrontLeft.collider != null && car.RearLeft.collider != null)
                midZ = (car.FrontLeft.collider.transform.localPosition.z + car.RearLeft.collider.transform.localPosition.z) * 0.5f;

            var named = new List<MeshRenderer>();
            foreach (var mr in allMrs)
            {
                if (lightSet.Contains(mr)) continue;
                string n = mr.name.ToLowerInvariant();
                if (n.Contains("spare") || n.Contains("steering") || n.Contains("volante") || n.Contains("movsteer")) continue;
                if (n.Contains("wheel") || n.Contains("tyre") || n.Contains("tire") || n.Contains("rim") || n.Contains("roda") || n.Contains("ruot"))
                {
                    Vector3 lc = GetLocalCenter(root.transform, mr);
                    Vector3 ls = GetLocalSize(mr);
                    if (lc.y < 0.85f && ls.x < 0.85f && ls.y < 1.15f && ls.z < 1.15f)
                        named.Add(mr);
                }
            }

            foreach (var mr in named)
            {
                Vector3 lc = GetLocalCenter(root.transform, mr);
                int q = (lc.z >= midZ ? 0 : 2) + (lc.x >= 0f ? 1 : 0);
                buckets[q].Add(mr);
            }

            bool all4 = buckets[0].Count > 0 && buckets[1].Count > 0 && buckets[2].Count > 0 && buckets[3].Count > 0;
            if (!all4)
            {
                foreach (var mr in allMrs)
                {
                    if (lightSet.Contains(mr)) continue;
                    string n = mr.name.ToLowerInvariant();
                    if (n.Contains("door") || n.Contains("mirror") || n.Contains("light") || n.Contains("glass") ||
                        n.Contains("seat") || n.Contains("bumper") || n.Contains("bonnet") || n.Contains("boot") ||
                        n.Contains("steering") || n.Contains("volante") || n.Contains("spare") || n.Contains("exhaust") ||
                        n.Contains("chassis") || n.Contains("body") || n.Contains("interior") || n.Contains("roof"))
                        continue;

                    Vector3 lc = GetLocalCenter(root.transform, mr);
                    Vector3 ls = GetLocalSize(mr);
                    if (ls.x < 0.85f && ls.y < 1.15f && ls.z < 1.15f &&
                        lc.y > 0.05f && lc.y < 0.85f &&
                        Mathf.Abs(lc.x) > 0.45f && Mathf.Abs(lc.z - midZ) > 0.55f)
                    {
                        int q = (lc.z >= midZ ? 0 : 2) + (lc.x >= 0f ? 1 : 0);
                        if (!buckets[q].Contains(mr)) buckets[q].Add(mr);
                    }
                }
            }

            return buckets;
        }

        private static (Mesh mesh, Material[] mats) CombineByMaterial(List<MeshRenderer> renderers, Matrix4x4 targetWorldToLocal, string meshName)
        {
            var matToCombines = new Dictionary<Material, List<CombineInstance>>();
            var matOrder = new List<Material>();

            foreach (var mr in renderers)
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Mesh src = mf.sharedMesh;
                Material[] mats = mr.sharedMaterials;
                Matrix4x4 mtx = targetWorldToLocal * mr.transform.localToWorldMatrix;

                int subCount = Mathf.Min(src.subMeshCount, mats != null ? mats.Length : 0);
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
                    list.Add(new CombineInstance
                    {
                        mesh = src,
                        subMeshIndex = s,
                        transform = mtx
                    });
                }
            }

            // Build one single-material submesh per unique Material, then combine submeshes into 1 multi-submesh Mesh
            var subMeshes = new List<CombineInstance>(matOrder.Count);
            var tempMeshes = new List<Mesh>(matOrder.Count);

            foreach (var mat in matOrder)
            {
                var m = new Mesh();
                m.indexFormat = IndexFormat.UInt32;
                m.CombineMeshes(matToCombines[mat].ToArray(), mergeSubMeshes: true, useMatrices: true);
                tempMeshes.Add(m);
                subMeshes.Add(new CombineInstance { mesh = m, subMeshIndex = 0, transform = Matrix4x4.identity });
            }

            var finalMesh = new Mesh();
            finalMesh.name = meshName;
            finalMesh.indexFormat = IndexFormat.UInt32;
            finalMesh.CombineMeshes(subMeshes.ToArray(), mergeSubMeshes: false, useMatrices: false);
            finalMesh.RecalculateBounds();

            foreach (var tm in tempMeshes) UnityEngine.Object.DestroyImmediate(tm);
            return (finalMesh, matOrder.ToArray());
        }

        private static Mesh DecimateToTarget(Mesh src, int maxTris, bool preserveExactBounds)
        {
            int curTris = src.triangles.Length / 3;
            if (curTris <= maxTris)
            {
                var copy = UnityEngine.Object.Instantiate(src);
                copy.name = src.name;
                return copy;
            }

            // Binary search spatial vertex-clustering grid resolution to hit <= maxTris with highest silhouette fidelity
            int lo = 12, hi = 240;
            Mesh best = null;
            int bestTris = int.MaxValue;

            for (int iter = 0; iter < 8; iter++)
            {
                int mid = (lo + hi) / 2;
                Mesh cand = ClusterDecimate(src, mid, preserveExactBounds);
                int t = cand.triangles.Length / 3;

                if (t <= maxTris)
                {
                    if (best != null) UnityEngine.Object.DestroyImmediate(best);
                    best = cand;
                    bestTris = t;
                    lo = mid + 1; // Try higher resolution for better visual fidelity
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(cand);
                    hi = mid - 1;
                }
            }

            if (best == null)
                best = ClusterDecimate(src, 12, preserveExactBounds);

            return best;
        }

        private static Mesh ClusterDecimate(Mesh src, int gridRes, bool preserveExactBounds)
        {
            Vector3[] verts = src.vertices;
            Vector3[] norms = src.normals;
            Vector2[] uvs = src.uv;
            bool hasNorms = norms != null && norms.Length == verts.Length;
            bool hasUvs = uvs != null && uvs.Length == verts.Length;

            Bounds b = src.bounds;
            float maxDim = Mathf.Max(0.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            float cellSize = maxDim / Mathf.Max(8, gridRes);

            // Track extreme vertices so outer silhouette/plate bounds never shrink noticeably
            int minXIdx = 0, maxXIdx = 0, minYIdx = 0, maxYIdx = 0, minZIdx = 0, maxZIdx = 0;
            if (preserveExactBounds && verts.Length > 0)
            {
                for (int i = 1; i < verts.Length; i++)
                {
                    if (verts[i].x < verts[minXIdx].x) minXIdx = i;
                    if (verts[i].x > verts[maxXIdx].x) maxXIdx = i;
                    if (verts[i].y < verts[minYIdx].y) minYIdx = i;
                    if (verts[i].y > verts[maxYIdx].y) maxYIdx = i;
                    if (verts[i].z < verts[minZIdx].z) minZIdx = i;
                    if (verts[i].z > verts[maxZIdx].z) maxZIdx = i;
                }
            }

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

            // Pin exact silhouette extremes for < 0.02m plate delta
            if (preserveExactBounds && verts.Length > 0)
            {
                newVerts[oldToNew[minXIdx]] = verts[minXIdx];
                newVerts[oldToNew[maxXIdx]] = verts[maxXIdx];
                newVerts[oldToNew[minYIdx]] = verts[minYIdx];
                newVerts[oldToNew[maxYIdx]] = verts[maxYIdx];
                newVerts[oldToNew[minZIdx]] = verts[minZIdx];
                newVerts[oldToNew[maxZIdx]] = verts[maxZIdx];
            }

            for (int i = 0; i < newVerts.Count; i++)
            {
                if (hasNorms && accumNorms[i].sqrMagnitude > 0.0001f)
                    accumNorms[i] = accumNorms[i].normalized;
                if (hasUvs && counts[i] > 1)
                    accumUvs[i] /= counts[i];
            }

            var dst = new Mesh();
            dst.name = src.name;
            dst.indexFormat = newVerts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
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

        private static Mesh SaveMeshAsset(Mesh mesh, string assetPath, ModelImporterMeshCompression compression)
        {
            MeshUtility.SetMeshCompression(mesh, compression);
            AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(mesh, assetPath);
            return AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        }

        private static void EnableReadWriteTemporarily(List<MeshRenderer> mrs, List<(ModelImporter mi, bool prev)> flipped)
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

        private static Vector3 GetLocalCenter(Transform root, MeshRenderer mr)
        {
            var mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
                return root.InverseTransformPoint(mf.transform.TransformPoint(mf.sharedMesh.bounds.center));
            return root.InverseTransformPoint(mr.bounds.center);
        }

        private static Vector3 GetLocalSize(MeshRenderer mr)
        {
            var mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Vector3 s = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
                return new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            }
            return mr.bounds.size;
        }

        private static Bounds ComputeLocalBoundsOfList(Transform root, List<MeshRenderer> list)
        {
            Bounds b = new Bounds();
            bool has = false;
            foreach (var mr in list)
            {
                Vector3 lc = GetLocalCenter(root, mr);
                Vector3 ls = GetLocalSize(mr);
                Bounds lb = new Bounds(lc, ls);
                if (!has) { b = lb; has = true; } else b.Encapsulate(lb);
            }
            return b;
        }
    }
}
