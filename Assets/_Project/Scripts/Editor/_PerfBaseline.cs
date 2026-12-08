using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEngine;

namespace HillDrive.Editor
{
    [Serializable]
    public class VehiclePerfSnapshot
    {
        public string prefabName;
        public int totalTriangles;
        public int lod0Triangles;
        public int meshRendererCount;
        public int lod0MeshRendererCount;
        public int skinnedMeshRendererCount;
        public int uniqueMaterialCount;
        public int wheelRendererCount;
        public bool hasLodGroup;
        public int lodCount;
        public int audioPlayOnAwakeCount;
        public int lightHeadNonNull;
        public int lightBrakeNonNull;
        public bool wheelBinderBoundInPlay;
        public string wheelBinderNotes;
        public Vector3 frontPlateLocalPos;
        public Vector3 rearPlateLocalPos;
    }

    [Serializable]
    public class PerfBaselineReport
    {
        public string timestampUtc;
        public List<VehiclePerfSnapshot> vehicles = new List<VehiclePerfSnapshot>();
    }

    public static class _PerfBaseline
    {
        [MenuItem("HillDrive/Optimization/Dump PerfBaseline.json")]
        public static void DumpBaselineMenu()
        {
            Debug.Log(DumpToPath("Builds/PerfBaseline.json"));
        }

        public static string DumpToPath(string outputPath)
        {
            var report = new PerfBaselineReport
            {
                timestampUtc = DateTime.UtcNow.ToString("o")
            };

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Vehicles" });
            Array.Sort(guids, (a, b) => string.CompareOrdinal(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b)));

            var sb = new StringBuilder();
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                var snap = MeasurePrefab(prefab);
                report.vehicles.Add(snap);
                sb.AppendLine($"{snap.prefabName,-12} | totalTris={snap.totalTriangles,9} | lod0Tris={snap.lod0Triangles,9} | MRs={snap.meshRendererCount,4} (LOD0={snap.lod0MeshRendererCount,4}) | mats={snap.uniqueMaterialCount,2} | wheels={snap.wheelRendererCount,4} | LODs={snap.lodCount} | PoA={snap.audioPlayOnAwakeCount} | bound={snap.wheelBinderBoundInPlay} ({snap.wheelBinderNotes})");
            }

            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(outputPath, JsonUtility.ToJson(report, true));
            return $"Saved {outputPath} ({report.vehicles.Count} vehicles):\n{sb}";
        }

        public static VehiclePerfSnapshot MeasurePrefab(GameObject prefab)
        {
            var snap = new VehiclePerfSnapshot { prefabName = prefab.name };
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.position = new Vector3(0f, 1000f, 0f);
            inst.transform.rotation = Quaternion.identity;

            try
            {
                var lodGroup = inst.GetComponentInChildren<LODGroup>(true);
                snap.hasLodGroup = lodGroup != null;
                HashSet<Renderer> lod0Set = null;
                if (lodGroup != null)
                {
                    var lods = lodGroup.GetLODs();
                    snap.lodCount = lods.Length;
                    if (lods.Length > 0 && lods[0].renderers != null && lods[0].renderers.Length > 0)
                        lod0Set = new HashSet<Renderer>(lods[0].renderers);
                }

                var mrs = inst.GetComponentsInChildren<MeshRenderer>(false);
                var smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>(false);
                snap.skinnedMeshRendererCount = smrs.Length;

                var matSet = new HashSet<Material>();
                int wheelMrs = 0;

                foreach (var mr in mrs)
                {
                    if (!mr.enabled) continue;
                    var mf = mr.GetComponent<MeshFilter>();
                    int tris = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.triangles.Length / 3 : 0;

                    snap.meshRendererCount++;
                    snap.totalTriangles += tris;

                    bool isLod0 = lod0Set == null || lod0Set.Contains(mr);
                    if (isLod0)
                    {
                        snap.lod0MeshRendererCount++;
                        snap.lod0Triangles += tris;
                    }

                    if (mr.sharedMaterials != null)
                        foreach (var m in mr.sharedMaterials) if (m != null) matSet.Add(m);

                    string n = mr.name.ToLowerInvariant();
                    if (n.Contains("wheel") || n.Contains("tire") || n.Contains("tyre") || n.Contains("rim") || n.Contains("roda"))
                        wheelMrs++;
                }

                snap.uniqueMaterialCount = matSet.Count;
                snap.wheelRendererCount = wheelMrs;

                foreach (var src in inst.GetComponentsInChildren<AudioSource>(true))
                    if (src.playOnAwake) snap.audioPlayOnAwakeCount++;

                // Measure CarLightsController serialized non-null counts
                var lc = inst.GetComponent<CarLightsController>();
                if (lc != null)
                {
                    var so = new SerializedObject(lc);
                    snap.lightHeadNonNull = CountNonNull(so.FindProperty("headlightRenderers"));
                    snap.lightBrakeNonNull = CountNonNull(so.FindProperty("brakeLightRenderers"));
                }

                // Measure NumberPlate bounds anchor (matches CarCustomizationApplier.EnsureTextOverlays)
                Bounds lb = ComputeLocalMeshBounds(inst.transform);
                float plateY = lb.min.y + lb.size.y * 0.24f;
                snap.frontPlateLocalPos = new Vector3(0f, plateY, lb.max.z - 0.06f);
                snap.rearPlateLocalPos = new Vector3(0f, plateY, lb.min.z + 0.08f);

                // Measure WheelVisualBinder
                var car = inst.GetComponent<CarController>();
                var wvb = inst.GetComponent<WheelVisualBinder>();
                if (wvb != null)
                {
                    snap.wheelBinderBoundInPlay = wvb.BindWheels(alignWheelColliders: false);
                    snap.wheelBinderNotes = wvb.AuditNotes;
                }
                else if (car != null && car.FrontLeft.visualTransform != null && car.RearRight.visualTransform != null)
                {
                    snap.wheelBinderBoundInPlay = true;
                    snap.wheelBinderNotes = "Native WheelVisuals";
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inst);
            }

            return snap;
        }

        private static int CountNonNull(SerializedProperty prop)
        {
            if (prop == null) return 0;
            int c = 0;
            for (int i = 0; i < prop.arraySize; i++)
                if (prop.GetArrayElementAtIndex(i).objectReferenceValue != null) c++;
            return c;
        }

        private static Bounds ComputeLocalMeshBounds(Transform root)
        {
            Bounds b = new Bounds(Vector3.up * 0.9f, new Vector3(1.8f, 1.6f, 4.2f));
            bool hasB = false;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled || mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 c = root.InverseTransformPoint(mf.transform.TransformPoint(mb.center));
                Vector3 s = Vector3.Scale(mb.size, mf.transform.lossyScale);
                Bounds lb = new Bounds(c, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
                if (!hasB) { b = lb; hasB = true; } else b.Encapsulate(lb);
            }
            return b;
        }
    }
}
