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
        [SerializeField] private Vector3 localAnchorOffset = new Vector3(0.32f, 1.46f, 0.86f);
        [SerializeField] private Vector3 localEulerOffset = new Vector3(5.5f, 0f, 0f);
        [SerializeField] private float baseFov = 76f;
        [SerializeField] private float maxFov = 86f;
        [SerializeField] private float maxFovSpeedKmh = 100f;
        [SerializeField] private float positionSmooth = 35f;
        [SerializeField] private float rotationSmooth = 24f;

        private Camera _cam;
        private float _lookYaw;
        private float _lookPitch;
        private bool _isLookDragging;

        public void OnLookDragStart() => _isLookDragging = true;

        public void AddLookDelta(float deltaYaw, float deltaPitch)
        {
            _lookYaw = Mathf.Clamp(_lookYaw + deltaYaw, -75f, 75f);
            _lookPitch = Mathf.Clamp(_lookPitch + deltaPitch, -25f, 25f);
        }

        public void OnLookDragEnd() => _isLookDragging = false;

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
                // Pull slightly back & upright with >=5 deg downward pitch so hood lift never clips dash/black panel
                localAnchorOffset = spec.fpvCameraLocalOffset + new Vector3(0f, 0.24f, 0.38f); // Fix7: eye dash ke upar, windshield ke paas, shards band
                localEulerOffset = new Vector3(Mathf.Clamp(spec.fpvCameraLocalEuler.x - 1.0f, 1.5f, 4.0f), spec.fpvCameraLocalEuler.y, spec.fpvCameraLocalEuler.z); // Fix7
                baseFov = Mathf.Clamp(Mathf.Max(76f, spec.cockpitFov), 75f, 82f);
                maxFov = Mathf.Clamp(baseFov + 8f, 82f, 92f);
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

            if (!_isLookDragging)
            {
                float resetT = 1f - Mathf.Exp(-10f * deltaTime);
                _lookYaw = Mathf.Lerp(_lookYaw, 0f, resetT);
                _lookPitch = Mathf.Lerp(_lookPitch, 0f, resetT);
            }

            Transform carT = targetCar.transform;
            Vector3 desiredPos = carT.TransformPoint(localAnchorOffset);
            // Stabilize horizon pitch against sudden suspension squat on throttle while keeping road slope
            Vector3 flatFwd = Vector3.ProjectOnPlane(carT.forward, Vector3.up);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = carT.forward;
            Quaternion slopeRot = Quaternion.LookRotation(Vector3.Slerp(flatFwd.normalized, carT.forward, 0.72f), Vector3.up);
            Quaternion desiredRot = slopeRot * Quaternion.Euler(localEulerOffset.x + _lookPitch, localEulerOffset.y + _lookYaw, 0f);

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
