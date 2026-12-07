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
        }

        public void SetTarget(CarController target)
        {
            targetCar = target;
            if (targetCar == null) return;

            var renderers = targetCar.GetComponentsInChildren<Renderer>(true);
            if (renderers != null && renderers.Length > 0)
            {
                Bounds localBounds = new Bounds(Vector3.zero, Vector3.zero);
                bool hasBounds = false;
                Transform carT = targetCar.transform;
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null) continue;
                    Vector3 localCenter = carT.InverseTransformPoint(renderers[i].bounds.center);
                    Vector3 ext = renderers[i].bounds.extents;
                    Bounds rb = new Bounds(localCenter, ext * 2f);
                    if (!hasBounds) { localBounds = rb; hasBounds = true; }
                    else localBounds.Encapsulate(rb);
                }

                if (hasBounds)
                {
                    float eyeY = Mathf.Clamp(localBounds.max.y * 0.78f, 1.15f, 1.72f);
                    float eyeZ = Mathf.Clamp(localBounds.max.z * 0.42f, 0.72f, 1.25f);
                    localAnchorOffset = new Vector3(0f, eyeY, eyeZ);
                }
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
