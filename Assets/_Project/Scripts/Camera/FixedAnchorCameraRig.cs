using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.CameraSystem
{
    /// <summary>
    /// Modular fixed-anchor camera rig attached relative to the vehicle (used for Hood and Cockpit/FPV views).
    /// </summary>
    public class FixedAnchorCameraRig : MonoBehaviour, ICarCameraRig
    {
        [SerializeField] private CarController targetCar;
        [SerializeField] private Vector3 localAnchorOffset = new Vector3(0f, 1.42f, 0.98f);
        [SerializeField] private Vector3 localEulerOffset = new Vector3(3f, 0f, 0f);
        [SerializeField] private float baseFov = 65f;
        [SerializeField] private float maxFov = 78f;
        [SerializeField] private float maxFovSpeedKmh = 100f;
        [SerializeField] private float positionSmooth = 35f;
        [SerializeField] private float rotationSmooth = 24f;

        private Camera _cam;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null) _cam.nearClipPlane = 0.08f;
        }

        public void SetTarget(CarController target)
        {
            targetCar = target;
            if (targetCar == null) return;

            // Prefer explicit per-vehicle calibrated FPV offset from CarSpecSO when authored
            var spec = targetCar.ActiveSpec;
            if (spec != null && spec.fpvCameraLocalOffset.sqrMagnitude > 0.01f)
            {
                localAnchorOffset = spec.fpvCameraLocalOffset;
                localEulerOffset = spec.fpvCameraLocalEuler;
                if (spec.cockpitFov >= 50f && spec.cockpitFov <= 90f) baseFov = spec.cockpitFov;
                return;
            }

            Bounds localBounds = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            Transform carT = targetCar.transform;
            var filters = targetCar.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                var mf = filters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 lc = carT.InverseTransformPoint(mf.transform.TransformPoint(mb.center));
                Vector3 ls = Vector3.Scale(mb.size, mf.transform.lossyScale);
                Bounds lb = new Bounds(lc, new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z)));
                if (!hasBounds) { localBounds = lb; hasBounds = true; }
                else localBounds.Encapsulate(lb);
            }

            if (hasBounds)
            {
                // Indian RHD driver eye position: slight right offset, upper cabin height, clear ahead of dash
                float eyeX = Mathf.Clamp(localBounds.extents.x * 0.30f, 0.24f, 0.38f);
                float eyeY = Mathf.Clamp(localBounds.max.y * 0.75f, 1.16f, 1.62f);
                float eyeZ = Mathf.Clamp(localBounds.max.z * 0.28f, 0.45f, 0.92f);
                localAnchorOffset = new Vector3(eyeX, eyeY, eyeZ);
            }
        }

        public void Configure(CarController target, Vector3 anchorOffset, Vector3 eulerOffset, float fovBase, float fovMax)
        {
            targetCar = target;
            localAnchorOffset = anchorOffset;
            localEulerOffset = eulerOffset;
            baseFov = fovBase;
            maxFov = fovMax;
        }

        public void TickCamera(float deltaTime)
        {
            if (targetCar == null) return;

            Transform carT = targetCar.transform;
            Vector3 desiredPos = carT.TransformPoint(localAnchorOffset);
            Quaternion desiredRot = carT.rotation * Quaternion.Euler(localEulerOffset);

            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-positionSmooth * deltaTime));
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, 1f - Mathf.Exp(-rotationSmooth * deltaTime));

            if (_cam != null)
            {
                float speedFactor = Mathf.Clamp01(targetCar.SpeedKmh / Mathf.Max(1f, maxFovSpeedKmh));
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, Mathf.Lerp(baseFov, maxFov, speedFactor), deltaTime * 5f);
            }
        }
    }
}
