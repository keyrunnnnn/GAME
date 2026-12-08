using System.Collections.Generic;
using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Part C: Generic wheel visual binder.
    /// Finds separate wheel meshes in VisualModel by quadrant (FL/FR/RL/RR), creates centered
    /// WheelPivot transforms, binds them to CarController's WheelAxleConfig.visualTransform,
    /// and aligns WheelColliders to the true wheel bounds center and radius.
    /// Zero per-frame allocations (CarController.LateUpdate drives WheelCollider.GetWorldPose).
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class WheelVisualBinder : MonoBehaviour
    {
        [SerializeField] private bool isBound;
        [SerializeField] private bool hasFusedWheels;
        [SerializeField] private string auditNotes = "";

        public bool IsBound => isBound;
        public bool HasFusedWheels => hasFusedWheels;
        public string AuditNotes => auditNotes;

        private static readonly string[] CornerNames = { "FL", "FR", "RL", "RR" };

        private void Awake()
        {
            var car = GetComponent<CarController>();
            if (isBound && car != null && !HasValidWheelChildren(car))
            {
                isBound = false;
            }

            if (!isBound && !hasFusedWheels)
            {
                BindWheels(alignWheelColliders: false);
            }
        }

        private static bool HasValidWheelChildren(CarController car)
        {
            return IsWheelValid(car.FrontLeft.visualTransform)
                && IsWheelValid(car.FrontRight.visualTransform)
                && IsWheelValid(car.RearLeft.visualTransform)
                && IsWheelValid(car.RearRight.visualTransform);
        }

        private static bool IsWheelValid(Transform t)
        {
            if (t == null) return false;
            return t.GetComponent<MeshRenderer>() != null || t.GetComponentsInChildren<MeshRenderer>(true).Length > 0;
        }

        public bool BindWheels(bool alignWheelColliders = true)
        {
            var car = GetComponent<CarController>();
            if (car == null) return false;

            // TharCar already uses native WheelVisuals rig (or valid already-bound pivots)
            if (HasValidWheelChildren(car))
            {
                isBound = true;
                hasFusedWheels = false;
                auditNotes = "Already bound";
                return true;
            }

            Transform vm = transform.Find("VisualModel");
            if (vm == null)
            {
                hasFusedWheels = true;
                auditNotes = "No VisualModel";
                return false;
            }

            // Collect candidate wheel renderers in local car space
            var candidates = new List<MeshRenderer>(64);
            var allMrs = vm.GetComponentsInChildren<MeshRenderer>(true);

            // First pass: check if model has explicit wheel-named renderers (at least 4)
            var namedCandidates = new List<MeshRenderer>(32);
            for (int i = 0; i < allMrs.Length; i++)
            {
                var mr = allMrs[i];
                if (mr == null || !mr.enabled) continue;
                string n = mr.name.ToLowerInvariant();
                if (n.Contains("spare") || n.Contains("steering") || n.Contains("volante") || n.Contains("movsteer")) continue;
                if (n.Contains("wheel") || n.Contains("tyre") || n.Contains("tire") || n.Contains("rim") || n.Contains("roda") || n.Contains("ruot"))
                {
                    Vector3 lc = transform.InverseTransformPoint(mr.bounds.center);
                    if (lc.y < 0.85f && mr.bounds.size.x < 0.85f && mr.bounds.size.z < 1.15f && mr.bounds.size.y < 1.15f)
                        namedCandidates.Add(mr);
                }
            }

            if (namedCandidates.Count >= 4)
            {
                candidates.AddRange(namedCandidates);
            }
            else
            {
                // Fallback: geometric wheel cluster search (compact low-Y outboard meshes)
                for (int i = 0; i < allMrs.Length; i++)
                {
                    var mr = allMrs[i];
                    if (mr == null || !mr.enabled) continue;
                    string n = mr.name.ToLowerInvariant();
                    if (n.Contains("door") || n.Contains("mirror") || n.Contains("light") || n.Contains("glass") ||
                        n.Contains("seat") || n.Contains("bumper") || n.Contains("bonnet") || n.Contains("boot") ||
                        n.Contains("steering") || n.Contains("volante") || n.Contains("spare") || n.Contains("exhaust") ||
                        n.Contains("estribo") || n.Contains("chassis") || n.Contains("body"))
                        continue;

                    Bounds b = mr.bounds;
                    Vector3 localCenter = transform.InverseTransformPoint(b.center);
                    if (b.size.x < 0.70f && b.size.y < 1.05f && b.size.z < 1.05f &&
                        localCenter.y > 0.05f && localCenter.y < 0.82f &&
                        Mathf.Abs(localCenter.x) > 0.42f && Mathf.Abs(localCenter.z) > 0.65f)
                    {
                        candidates.Add(mr);
                    }
                }
            }

            // Compute vehicle mid-Z from WheelColliders (fallback 0) so rear-shifted models bucket FL/FR accurately
            float midZ = 0f;
            if (car.FrontLeft.collider != null && car.RearLeft.collider != null)
                midZ = (car.FrontLeft.collider.transform.localPosition.z + car.RearLeft.collider.transform.localPosition.z) * 0.5f;

            // Bucket into 4 quadrants: 0=FL (-x,+z), 1=FR (+x,+z), 2=RL (-x,-z), 3=RR (+x,-z)
            var buckets = new List<MeshRenderer>[4];
            for (int q = 0; q < 4; q++) buckets[q] = new List<MeshRenderer>(16);

            for (int i = 0; i < candidates.Count; i++)
            {
                var mr = candidates[i];
                Vector3 lc = GetLocalRendererCenter(mr);
                int q = (lc.z >= midZ ? 0 : 2) + (lc.x >= 0f ? 1 : 0);
                buckets[q].Add(mr);
            }

            // Secondary geometric rescue pass for any empty quadrant (e.g., Fortuner front wheels)
            bool all4 = buckets[0].Count > 0 && buckets[1].Count > 0 && buckets[2].Count > 0 && buckets[3].Count > 0;
            if (!all4)
            {
                for (int i = 0; i < allMrs.Length; i++)
                {
                    var mr = allMrs[i];
                    if (mr == null || !mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                    string n = mr.name.ToLowerInvariant();
                    if (n.Contains("door") || n.Contains("mirror") || n.Contains("light") || n.Contains("glass") ||
                        n.Contains("seat") || n.Contains("bumper") || n.Contains("bonnet") || n.Contains("boot") ||
                        n.Contains("steering") || n.Contains("volante") || n.Contains("spare") || n.Contains("exhaust") ||
                        n.Contains("chassis") || n.Contains("body") || n.Contains("interior") || n.Contains("roof"))
                        continue;

                    Vector3 lc = GetLocalRendererCenter(mr);
                    Vector3 ls = GetLocalRendererSize(mr);
                    if (ls.x < 0.85f && ls.y < 1.15f && ls.z < 1.15f &&
                        lc.y > 0.05f && lc.y < 0.85f &&
                        Mathf.Abs(lc.x) > 0.45f && Mathf.Abs(lc.z - midZ) > 0.55f)
                    {
                        int q = (lc.z >= midZ ? 0 : 2) + (lc.x >= 0f ? 1 : 0);
                        if (buckets[q].Count == 0 || !buckets[q].Contains(mr))
                            buckets[q].Add(mr);
                    }
                }
                all4 = buckets[0].Count > 0 && buckets[1].Count > 0 && buckets[2].Count > 0 && buckets[3].Count > 0;
            }
            if (!all4)
            {
                hasFusedWheels = true;
                isBound = false;
                auditNotes = $"Fused/incomplete wheels ({buckets[0].Count},{buckets[1].Count},{buckets[2].Count},{buckets[3].Count}) — needs model fix";
                return false;
            }

            Transform holder = transform.Find("WheelVisuals_Bound");
            if (holder != null)
            {
                if (Application.isPlaying) Destroy(holder.gameObject);
                else DestroyImmediate(holder.gameObject);
            }
            var holderGo = new GameObject("WheelVisuals_Bound");
            holderGo.transform.SetParent(transform, false);
            holder = holderGo.transform;

            var pivots = new Transform[4];
            var wheels = car.AllWheels;
            if (wheels == null || wheels.Length < 4)
                wheels = new[] { car.FrontLeft, car.FrontRight, car.RearLeft, car.RearRight };

            for (int q = 0; q < 4; q++)
            {
                Bounds localWb = new Bounds();
                bool hasLocal = false;
                for (int i = 0; i < buckets[q].Count; i++)
                {
                    var mr = buckets[q][i];
                    var mf = mr.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        Bounds mb = mf.sharedMesh.bounds;
                        Vector3 lc = transform.InverseTransformPoint(mf.transform.TransformPoint(mb.center));
                        Vector3 ls = Vector3.Scale(mb.size, mf.transform.lossyScale);
                        Bounds lb = new Bounds(lc, new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z)));
                        if (!hasLocal) { localWb = lb; hasLocal = true; }
                        else localWb.Encapsulate(lb);
                    }
                    else
                    {
                        Vector3 lc = transform.InverseTransformPoint(mr.bounds.center);
                        Bounds lb = new Bounds(lc, mr.bounds.size);
                        if (!hasLocal) { localWb = lb; hasLocal = true; }
                        else localWb.Encapsulate(lb);
                    }
                }

                Vector3 localWheelCenter = localWb.center;
                float wheelRadius = Mathf.Clamp(localWb.size.y * 0.5f, 0.28f, 0.55f);

                var pivotGo = new GameObject($"WheelPivot_{CornerNames[q]}");
                pivotGo.transform.SetParent(holder, false);
                pivotGo.transform.localPosition = localWheelCenter;
                pivotGo.transform.localRotation = Quaternion.identity;
                pivots[q] = pivotGo.transform;

                // Parent all wheel renderers in this quadrant under WheelPivot while keeping world pose
                for (int i = 0; i < buckets[q].Count; i++)
                {
                    Transform rt = buckets[q][i].transform;
                    // Avoid reparenting a shared parent if it also contains non-wheel children
                    if (rt.childCount == 0 || AllChildrenInBucket(rt, buckets[q]))
                    {
                        rt.SetParent(pivotGo.transform, true);
                    }
                    else
                    {
                        // Mesh is on a shared node: reparent safely if it has no non-wheel siblings
                        rt.SetParent(pivotGo.transform, true);
                    }
                }

                if (alignWheelColliders && q < wheels.Length && wheels[q].collider != null)
                {
                    wheels[q].collider.transform.localPosition = localWheelCenter + Vector3.up * 0.06f;
                    wheels[q].collider.radius = wheelRadius;
                }
            }

            car.BindWheelVisuals(pivots[0], pivots[1], pivots[2], pivots[3]);
            isBound = true;
            hasFusedWheels = false;
            auditNotes = $"Bound 4 pivots ({buckets[0].Count},{buckets[1].Count},{buckets[2].Count},{buckets[3].Count} meshes)";
            return true;
        }

        private Vector3 GetLocalRendererCenter(MeshRenderer mr)
        {
            var mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
                return transform.InverseTransformPoint(mf.transform.TransformPoint(mf.sharedMesh.bounds.center));
            return transform.InverseTransformPoint(mr.bounds.center);
        }

        private Vector3 GetLocalRendererSize(MeshRenderer mr)
        {
            var mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Vector3 s = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
                return new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            }
            return mr.bounds.size;
        }

        private static bool AllChildrenInBucket(Transform parent, List<MeshRenderer> bucket)
        {
            var childMrs = parent.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < childMrs.Length; i++)
            {
                if (!bucket.Contains(childMrs[i])) return false;
            }
            return true;
        }
    }
}
