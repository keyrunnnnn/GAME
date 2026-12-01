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
        [SerializeField] private Vector3 localAnchorOffset = new Vector3(0f, 1.48f, 0.55f);
        [SerializeField] private Vector3 localEulerOffset = new Vector3(4f, 0f, 0f);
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
