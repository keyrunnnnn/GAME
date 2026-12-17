using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.CameraSystem
{
    /// <summary>
    /// Modular camera rig contract so FPV, hood, and orbit cameras can be plugged into a camera manager later.
    /// </summary>
    public interface ICarCameraRig
    {
        void SetTarget(CarController target);
        void TickCamera(float deltaTime);
    }

    /// <summary>
    /// Smooth 3rd-person chase camera with follow lag, speed-based FOV, and terrain/obstacle collision avoidance.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ChaseCameraController : MonoBehaviour, ICarCameraRig
    {
        [Header("Target")]
        [SerializeField] private CarController targetCar;

        [Header("Offset & Framing")]
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 3.1f, -7.2f); // Fix5: bonnet se door, upar-peeche
        [SerializeField] private Vector3 lookTargetOffset = new Vector3(0f, 1.2f, 3.0f);

        [Header("Touch Orbit / Free Look")]
        [SerializeField] private float orbitSmoothSpeed = 14f;
        [SerializeField] private float minPitch = -15f;
        [SerializeField] private float maxPitch = 48f;
        [SerializeField] private float autoRealignDelayMoving = 1.0f;
        [SerializeField] private float autoRealignDelayStationary = 3.5f;
        [SerializeField] private float autoRealignSpeed = 80f;

        [Header("Lag & Smoothing")]
        [SerializeField] private float positionDamping = 6.5f;
        [SerializeField] private float rotationDamping = 7.5f;

        [Header("Speed FOV")]
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float maxFov = 74f;
        [SerializeField] private float maxFovSpeedKmh = 100f;
        [SerializeField] private float fovSmoothSpeed = 4.5f;

        [Header("Collision Avoidance")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private float probeRadius = 0.35f;
        [SerializeField] private float minClearanceAboveTerrain = 0.75f;

        private Camera _cam;
        private float _orbitYaw;
        private float _orbitPitch;
        private float _targetOrbitYaw;
        private float _targetOrbitPitch;
        private bool _isDraggingOrbit;
        private float _lastDragEndTime;

        public bool IsUserOrbiting => _isDraggingOrbit || Mathf.Abs(_orbitYaw) > 1.5f || Mathf.Abs(_orbitPitch) > 1.5f;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null) _cam.fieldOfView = baseFov;
        }

        public void SetTarget(CarController target)
        {
            targetCar = target;
        }

        public void OnOrbitDragStart()
        {
            _isDraggingOrbit = true;
        }

        public void AddOrbitDelta(float deltaYaw, float deltaPitch)
        {
            _targetOrbitYaw += deltaYaw;
            if (_targetOrbitYaw > 180f) { _targetOrbitYaw -= 360f; _orbitYaw -= 360f; }
            else if (_targetOrbitYaw < -180f) { _targetOrbitYaw += 360f; _orbitYaw += 360f; }

            _targetOrbitPitch = Mathf.Clamp(_targetOrbitPitch + deltaPitch, minPitch, maxPitch);
        }

        public void OnOrbitDragEnd()
        {
            _isDraggingOrbit = false;
            _lastDragEndTime = Time.time;
        }

        public void ResetOrbit()
        {
            _targetOrbitYaw = 0f;
            _targetOrbitPitch = 0f;
        }

        private void LateUpdate()
        {
            TickCamera(Time.deltaTime);
        }

        public void TickCamera(float deltaTime)
        {
            if (targetCar == null) return;

            // Auto-realign camera back behind vehicle when player is not actively dragging
            if (!_isDraggingOrbit)
            {
                float timeSinceDrag = Time.time - _lastDragEndTime;
                bool isDriving = targetCar.SpeedKmh > 10f;
                float delay = isDriving ? autoRealignDelayMoving : autoRealignDelayStationary;

                if (timeSinceDrag > delay)
                {
                    float speedBonus = isDriving ? (targetCar.SpeedKmh * 0.04f) : 0f;
                    float realignStep = (autoRealignSpeed * (1f + speedBonus)) * deltaTime;

                    _targetOrbitYaw = Mathf.MoveTowards(_targetOrbitYaw, 0f, realignStep);
                    _targetOrbitPitch = Mathf.MoveTowards(_targetOrbitPitch, 0f, realignStep * 0.6f);
                }
            }

            _orbitYaw = Mathf.Lerp(_orbitYaw, _targetOrbitYaw, 1f - Mathf.Exp(-orbitSmoothSpeed * deltaTime));
            _orbitPitch = Mathf.Lerp(_orbitPitch, _targetOrbitPitch, 1f - Mathf.Exp(-orbitSmoothSpeed * deltaTime));

            Transform t = targetCar.transform;
            Vector3 flatForward = new Vector3(t.forward.x, 0f, t.forward.z);
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
            Quaternion yawBasis = Quaternion.LookRotation(flatForward.normalized, Vector3.up);

            // Combine vehicle orientation with touch orbit offset
            Quaternion orbitRotation = Quaternion.Euler(_orbitPitch, _orbitYaw, 0f);
            Quaternion combinedBasis = yawBasis * orbitRotation;

            Vector3 pivot = t.position + Vector3.up * lookTargetOffset.y;
            Vector3 offsetFromPivot = new Vector3(localOffset.x, localOffset.y - lookTargetOffset.y, localOffset.z);
            Vector3 desiredPos = pivot + combinedBasis * offsetFromPivot;

            // Prevent camera from clipping through terrain or mountain walls
            Vector3 toCam = desiredPos - pivot;
            float dist = toCam.magnitude;
            if (dist > 0.1f)
            {
                Vector3 dir = toCam / dist;
                if (Physics.SphereCast(pivot, probeRadius, dir, out RaycastHit hit, dist, collisionMask, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.transform.IsChildOf(t))
                    {
                        desiredPos = pivot + dir * Mathf.Max(1.8f, hit.distance - 0.15f);
                    }
                }
            }

            if (Terrain.activeTerrain != null)
            {
                float terrainY = Terrain.activeTerrain.SampleHeight(desiredPos) + Terrain.activeTerrain.transform.position.y;
                if (desiredPos.y < terrainY + minClearanceAboveTerrain)
                    desiredPos.y = terrainY + minClearanceAboveTerrain;
            }

            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-positionDamping * deltaTime));

            Vector3 lookPoint = pivot + combinedBasis * new Vector3(0f, 0f, lookTargetOffset.z);
            Quaternion desiredRot = Quaternion.LookRotation((lookPoint - transform.position).normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, 1f - Mathf.Exp(-rotationDamping * deltaTime));

            if (_cam != null)
            {
                float speedFactor = Mathf.Clamp01(targetCar.SpeedKmh / Mathf.Max(1f, maxFovSpeedKmh));
                float targetFov = Mathf.Lerp(baseFov, maxFov, speedFactor);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, deltaTime * fovSmoothSpeed);
            }
        }
    }
}
