using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Animates the 3D cockpit steering wheel and live speedometer needle inside FPV view.
    /// </summary>
    public class CockpitDashboardAnimator : MonoBehaviour
    {
        [SerializeField] private CarController car;
        [SerializeField] private Transform steeringWheelMesh;
        [SerializeField] private Transform speedNeedleMesh;
        [SerializeField] private float maxVisualSpinDegrees = 180f;
        [SerializeField] private float needleMaxSpeedKmh = 110f;

        private Quaternion _baseWheelRot = Quaternion.identity;
        private Quaternion _baseNeedleRot = Quaternion.identity;

        private void Awake()
        {
            if (car == null) car = GetComponentInParent<CarController>();
            if (steeringWheelMesh != null) _baseWheelRot = steeringWheelMesh.localRotation;
            if (speedNeedleMesh != null) _baseNeedleRot = speedNeedleMesh.localRotation;
        }

        private void LateUpdate()
        {
            if (car == null) return;

            if (steeringWheelMesh != null)
            {
                float angle = -car.SteerNormalized * maxVisualSpinDegrees;
                steeringWheelMesh.localRotation = _baseWheelRot * Quaternion.Euler(0f, 0f, angle);
            }

            if (speedNeedleMesh != null)
            {
                float t = Mathf.Clamp01(car.SpeedKmh / Mathf.Max(1f, needleMaxSpeedKmh));
                float needleAngle = Mathf.Lerp(115f, -115f, t);
                speedNeedleMesh.localRotation = _baseNeedleRot * Quaternion.Euler(0f, 0f, needleAngle);
            }
        }
    }
}
