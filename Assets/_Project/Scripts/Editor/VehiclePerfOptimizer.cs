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
                var wheelBuckets = CollectWheelQuadrants(origPrefab, root, car, allMrs, lightSet, isTharNative);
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

                // 4. Combine & decimate ALL meshes into 1:1 metric root space BEFORE modifying VisualModel's transform
                //    (Critical: some car prefabs have VisualModel scale = 0.01, 0.03, 89.9, 101.71 or rot = 180/270!)
                string[] corners = { "FL", "FR", "RL", "RR" };
                var wheelMeshes = new Mesh[4];
                var wheelMatsArr = new Material[4][];
                var wheelCentersInRoot = new Vector3[4];

                for (int q = 0; q < 4; q++)
                {
                    Bounds wb = ComputeLocalBoundsOfList(root.transform, wheelBuckets[q]);
                    Vector3 wheelCenterInRoot = wb.center;
                    wheelCentersInRoot[q] = wheelCenterInRoot;

                    // Combine into local wheel space centered at wheelCenterInRoot with exact 1:1 root scale & rotation
                    Matrix4x4 wheelWorldToLocal = Matrix4x4.TRS(root.transform.TransformPoint(wheelCenterInRoot), root.transform.rotation, Vector3.one).inverse;
                    var (combinedWheel, wheelMats) = CombineByMaterial(wheelBuckets[q], wheelWorldToLocal, $"{carId}_Wheel_{corners[q]}");
                    Mesh decWheel = DecimateToTarget(combinedWheel, wheelTargetEach, preserveExactBounds: true);
                    decWheel.name = $"{carId}_Wheel_{corners[q]}_LOD0";

                    string wPath = $"{outDir}/{carId}_Wheel_{corners[q]}.asset";
                    wheelMeshes[q] = SaveMeshAsset(decWheel, wPath, ModelImporterMeshCompression.Off);
                    wheelMatsArr[q] = wheelMats;
                }

                // 5. Combine & decimate static Body into 3 LOD meshes in 1:1 metric root space
                var (combinedBody, bodyMats) = CombineByMaterial(bodyMrs, rootW2L, $"{carId}_Body");
                Mesh bodyLod0 = DecimateToTarget(combinedBody, bodyLod0Target, preserveExactBounds: true);
                Mesh bodyLod1 = DecimateToTarget(combinedBody, bodyLod1Target, preserveExactBounds: false);
                Mesh bodyLod2 = DecimateToTarget(combinedBody, bodyLod2Target, preserveExactBounds: false);

                bodyLod0.name = $"{carId}_Body_LOD0";
                bodyLod1.name = $"{carId}_Body_LOD1";
                bodyLod2.name = $"{carId}_Body_LOD2";

                Mesh savedLod0 = SaveMeshAsset(bodyLod0, $"{outDir}/{carId}_Body_LOD0.asset", ModelImporterMeshCompression.Off);
                Mesh savedLod1 = SaveMeshAsset(bodyLod1, $"{outDir}/{carId}_Body_LOD1.asset", ModelImporterMeshCompression.Medium);
                Mesh savedLod2 = SaveMeshAsset(bodyLod2, $"{outDir}/{carId}_Body_LOD2.asset", ModelImporterMeshCompression.Medium);

                // 6. Combine & save Light meshes in 1:1 metric root space BEFORE modifying VisualModel transform
                var lightSpecs = PreparePreservedLightMeshes(root, rootW2L, lightSet, carId, outDir);

                // 7. Delete ALL old raw visual children BEFORE resetting VisualModel to identity (1:1 metric space)
                var wvbHolder = root.transform.Find("WheelVisuals_Bound");
                if (wvbHolder != null) UnityEngine.Object.DestroyImmediate(wvbHolder.gameObject);

                var toDelete = new List<GameObject>();
                foreach (Transform ch in vm)
                    toDelete.Add(ch.gameObject);

                if (isTharNative)
                {
                    foreach (var mr in allMrs)
                    {
                        if (mr != null && !mr.transform.IsChildOf(vm))
                        {
                            var mf = mr.GetComponent<MeshFilter>();
                            UnityEngine.Object.DestroyImmediate(mr);
                            if (mf != null) UnityEngine.Object.DestroyImmediate(mf);
                        }
                    }
                }
                foreach (var go in toDelete)
                    UnityEngine.Object.DestroyImmediate(go);

                // Normalize VisualModel to clean 1:1 identity transform so all baked root-space meshes align with 0.000m error
                vm.localPosition = Vector3.zero;
                vm.localRotation = Quaternion.identity;
                vm.localScale = Vector3.one;

                // Attach 4 clean single-MR multi-submesh wheels
                var newWheelRenderers = new List<Renderer>(4);
                var newWheelTransforms = new Transform[4];
                for (int q = 0; q < 4; q++)
                {
                    var wGo = new GameObject($"Wheel_{corners[q]}");
                    wGo.transform.SetParent(vm, false);
                    wGo.transform.localPosition = wheelCentersInRoot[q];
                    wGo.transform.localRotation = Quaternion.identity;
                    wGo.transform.localScale = Vector3.one;
                    wGo.AddComponent<MeshFilter>().sharedMesh = wheelMeshes[q];
                    var wMr = wGo.AddComponent<MeshRenderer>();
                    wMr.sharedMaterials = wheelMatsArr[q];
                    newWheelRenderers.Add(wMr);
                    newWheelTransforms[q] = wGo.transform;
                }

                // Attach Body LOD0/1/2
                var lod0Mr = CreateChildMeshObj(vm, "Body_LOD0", savedLod0, bodyMats);
                var lod1Mr = CreateChildMeshObj(vm, "Body_LOD1", savedLod1, bodyMats);
                var lod2Mr = CreateChildMeshObj(vm, "Body_LOD2", savedLod2, bodyMats);

                // Attach preserved Light children & rewire CarLightsController
                var preservedLightMrs = AttachPreservedLightChildren(root, vm, lightSpecs);

                if (isTharNative && car != null)
                    car.BindWheelVisuals(newWheelTransforms[0], newWheelTransforms[1], newWheelTransforms[2], newWheelTransforms[3]);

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

        private struct PreservedLightData
        {
            public Mesh headMesh; public Material[] headMats;
            public Mesh brakeMesh; public Material[] brakeMats;
            public Mesh revMesh; public Material[] revMats;
        }

        private static PreservedLightData PreparePreservedLightMeshes(GameObject root, Matrix4x4 rootW2L, HashSet<MeshRenderer> lightSet, string carId, string outDir)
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

            var data = new PreservedLightData();
            if (headList.Count > 0)
            {
                var (m, mats) = CombineByMaterial(headList, rootW2L, $"{carId}_Headlights");
                m = DecimateToTarget(m, 1500, false);
                data.headMesh = SaveMeshAsset(m, $"{outDir}/{carId}_Headlights.asset", ModelImporterMeshCompression.Off);
                data.headMats = mats;
            }
            if (brakeList.Count > 0)
            {
                var (m, mats) = CombineByMaterial(brakeList, rootW2L, $"{carId}_BrakeLights");
                m = DecimateToTarget(m, 1500, false);
                data.brakeMesh = SaveMeshAsset(m, $"{outDir}/{carId}_BrakeLights.asset", ModelImporterMeshCompression.Off);
                data.brakeMats = mats;
            }
            if (revList.Count > 0)
            {
                var (m, mats) = CombineByMaterial(revList, rootW2L, $"{carId}_ReverseLights");
                m = DecimateToTarget(m, 800, false);
                data.revMesh = SaveMeshAsset(m, $"{outDir}/{carId}_ReverseLights.asset", ModelImporterMeshCompression.Off);
                data.revMats = mats;
            }
            return data;
        }

        private static List<Renderer> AttachPreservedLightChildren(GameObject root, Transform vm, PreservedLightData data)
        {
            var result = new List<Renderer>();
            Renderer headMr = null, brakeMr = null, revMr = null;

            if (data.headMesh != null)
            {
                headMr = CreateChildMeshObj(vm, "Headlight_Lenses", data.headMesh, data.headMats);
                result.Add(headMr);
            }
            if (data.brakeMesh != null)
            {
                brakeMr = CreateChildMeshObj(vm, "BrakeLight_Lenses", data.brakeMesh, data.brakeMats);
                result.Add(brakeMr);
            }
            if (data.revMesh != null)
            {
                revMr = CreateChildMeshObj(vm, "ReverseLight_Lenses", data.revMesh, data.revMats);
                result.Add(revMr);
            }

            // Rewire CarLightsController serialized references cleanly if present
            var lc = root.GetComponent<CarLightsController>();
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

        private static List<MeshRenderer>[] CollectWheelQuadrants(GameObject origPrefab, GameObject root, CarController car, List<MeshRenderer> allMrs, HashSet<MeshRenderer> lightSet, bool isTharNative)
        {
            var buckets = new List<MeshRenderer>[4];
            for (int q = 0; q < 4; q++) buckets[q] = new List<MeshRenderer>();

            if (!isTharNative && origPrefab != null)
            {
                // Instantiate origPrefab into the active scene so mr.bounds matches runtime WheelVisualBinder 100%
                var tempInst = UnityEngine.Object.Instantiate(origPrefab);
                try
                {
                    var tempWvb = tempInst.GetComponent<WheelVisualBinder>();
                    var tempCar = tempInst.GetComponent<CarController>();
                    if (tempWvb != null && tempWvb.BindWheels(false) && tempCar != null)
                    {
                        Transform[] tempWts = { tempCar.FrontLeft.visualTransform, tempCar.FrontRight.visualTransform, tempCar.RearLeft.visualTransform, tempCar.RearRight.visualTransform };
                        WheelCollider[] wcs = { car?.FrontLeft.collider, car?.FrontRight.collider, car?.RearLeft.collider, car?.RearRight.collider };
                        for (int q = 0; q < 4; q++)
                        {
                            if (tempWts[q] == null) continue;
                            Vector3 wcLocal = (wcs[q] != null) ? root.transform.InverseTransformPoint(wcs[q].transform.position) : Vector3.zero;
                            var matched = new List<MeshRenderer>();
                            foreach (var tmr in tempWts[q].GetComponentsInChildren<MeshRenderer>(true))
                            {
                                foreach (var mr in allMrs)
                                {
                                    if (mr.name == tmr.name && !matched.Contains(mr))
                                    {
                                        matched.Add(mr);
                                        break;
                                    }
                                }
                            }
                            // Exclude distant non-wheel outliers (>0.45m XZ from WheelCollider) if multiple meshes exist so combined wheel bounds stay <= 1.10m
                            if (matched.Count > 1 && wcs[q] != null)
                            {
                                var tight = new List<MeshRenderer>();
                                foreach (var mr in matched)
                                {
                                    Vector3 lc = GetLocalCenter(root.transform, mr);
                                    if (Mathf.Abs(lc.x - wcLocal.x) <= 0.45f && Mathf.Abs(lc.z - wcLocal.z) <= 0.45f)
                                        tight.Add(mr);
                                }
                                if (tight.Count > 0) matched = tight;
                            }
                            buckets[q].AddRange(matched);
                        }
                        if (buckets[0].Count > 0 && buckets[1].Count > 0 && buckets[2].Count > 0 && buckets[3].Count > 0)
                            return buckets;
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tempInst);
                }
            }

            if (car != null &&
                car.FrontLeft.visualTransform != null && car.FrontRight.visualTransform != null &&
                car.RearLeft.visualTransform != null && car.RearRight.visualTransform != null)
            {
                Transform[] wts = { car.FrontLeft.visualTransform, car.FrontRight.visualTransform, car.RearLeft.visualTransform, car.RearRight.visualTransform };
                for (int q = 0; q < 4; q++)
                {
                    foreach (var mr in wts[q].GetComponentsInChildren<MeshRenderer>(true))
                        if (mr.enabled && mr.GetComponent<MeshFilter>()?.sharedMesh != null) buckets[q].Add(mr);
                }
                if (buckets[0].Count > 0 && buckets[1].Count > 0 && buckets[2].Count > 0 && buckets[3].Count > 0)
                    return buckets;
            }

            float midZ = 0f;
            Vector3[] wcPos = new Vector3[4];
            bool hasWcs = car != null &&
                          car.FrontLeft.collider != null && car.FrontRight.collider != null &&
                          car.RearLeft.collider != null && car.RearRight.collider != null;
            if (hasWcs)
            {
                wcPos[0] = root.transform.InverseTransformPoint(car.FrontLeft.collider.transform.position);
                wcPos[1] = root.transform.InverseTransformPoint(car.FrontRight.collider.transform.position);
                wcPos[2] = root.transform.InverseTransformPoint(car.RearLeft.collider.transform.position);
                wcPos[3] = root.transform.InverseTransformPoint(car.RearRight.collider.transform.position);
                midZ = (wcPos[0].z + wcPos[2].z) * 0.5f;
            }

            // Helper: checks if candidate mesh is wheel-sized (not a full-car combined mesh or body panel)
            bool FitsWheelVolume(Vector3 lc, Vector3 ls, int q, float maxDx, float maxDz)
            {
                return lc.y < 0.85f && ls.x < 0.85f && ls.y < 1.15f && ls.z < 1.15f;
            }

            // Pass 1: explicitly wheel-named renderers tightly near their quadrant WheelCollider
            foreach (var mr in allMrs)
            {
                if (lightSet.Contains(mr)) continue;
                string n = mr.name.ToLowerInvariant();
                if (n.Contains("spare") || n.Contains("steering") || n.Contains("volante") || n.Contains("movsteer") ||
                    n.Contains("well") || n.Contains("arch") || n.Contains("fender") || n.Contains("mud") ||
                    n.Contains("flare") || n.Contains("guard") || n.Contains("liner") || n.Contains("caliper"))
                    continue;

                if (n.Contains("wheel") || n.Contains("tyre") || n.Contains("tire") || n.Contains("rim") || n.Contains("roda") || n.Contains("ruot"))
                {
                    Vector3 lc = GetLocalCenter(root.transform, mr);
                    Vector3 ls = GetLocalSize(mr);
                    int q = (lc.z >= midZ ? 0 : 2) + (lc.x >= 0f ? 1 : 0);
                    if (FitsWheelVolume(lc, ls, q, 0.35f, 0.40f))
                        buckets[q].Add(mr);
                }
            }

            // Pass 2: for any empty quadrant, geometric proximity search strictly around that quadrant's WheelCollider
            bool all4 = buckets[0].Count > 0 && buckets[1].Count > 0 && buckets[2].Count > 0 && buckets[3].Count > 0;
            if (!all4)
            {
                for (int pass = 0; pass < 2 && !all4; pass++)
                {
                    float maxDx = pass == 0 ? 0.35f : 0.50f;
                    float maxDz = pass == 0 ? 0.38f : 0.52f;
                    foreach (var mr in allMrs)
                    {
                        if (lightSet.Contains(mr)) continue;
                        string n = mr.name.ToLowerInvariant();
                        if (n.Contains("door") || n.Contains("mirror") || n.Contains("light") || n.Contains("glass") ||
                            n.Contains("seat") || n.Contains("bumper") || n.Contains("bonnet") || n.Contains("boot") ||
                            n.Contains("steering") || n.Contains("volante") || n.Contains("spare") || n.Contains("exhaust") ||
                            n.Contains("chassis") || n.Contains("body") || n.Contains("interior") || n.Contains("roof") ||
                            n.Contains("fender") || n.Contains("arch") || n.Contains("mud") || n.Contains("caliper"))
                            continue;

                        Vector3 lc = GetLocalCenter(root.transform, mr);
                        Vector3 ls = GetLocalSize(mr);
                        int q = (lc.z >= midZ ? 0 : 2) + (lc.x >= 0f ? 1 : 0);
                        if (buckets[q].Count == 0 || pass == 0)
                        {
                            if (lc.y > 0.05f && Math.Abs(lc.x) > 0.42f && Math.Abs(lc.z - midZ) > 0.55f &&
                                FitsWheelVolume(lc, ls, q, maxDx, maxDz))
                            {
                                if (!buckets[q].Contains(mr)) buckets[q].Add(mr);
                            }
                        }
                    }
                    all4 = buckets[0].Count > 0 && buckets[1].Count > 0 && buckets[2].Count > 0 && buckets[3].Count > 0;
                }
            }

            return buckets;
        }

        private static (Mesh mesh, Material[] mats) CombineByMaterial(List<MeshRenderer> renderers, Matrix4x4 targetWorldToLocal, string meshName)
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
                Matrix4x4 mtx = targetWorldToLocal * mr.transform.localToWorldMatrix;
                bool negDet = mtx.determinant < 0f;
                Mesh useMesh = src;

                if (negDet)
                {
                    // Flip triangle winding so mirrored parts render outward when baked into a positive-scale mesh
                    var copy = UnityEngine.Object.Instantiate(src);
                    for (int s = 0; s < copy.subMeshCount; s++)
                    {
                        var tris = copy.GetTriangles(s);
                        for (int t = 0; t < tris.Length; t += 3)
                        {
                            int tmp = tris[t + 1];
                            tris[t + 1] = tris[t + 2];
                            tris[t + 2] = tmp;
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
                    list.Add(new CombineInstance
                    {
                        mesh = useMesh,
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
            foreach (var ft in flippedTemps) UnityEngine.Object.DestroyImmediate(ft);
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
