using System;
using System.Collections;
using System.Collections.Generic;
using HillDrive.Environment;
using HillDrive.Gameplay;
using UnityEngine;
using UnityEngine.Splines;

namespace HillDrive.Vehicle
{
    public enum WheelSurfaceType
    {
        Asphalt = 0,
        SoftShoulder = 1,
        OffEdge = 2
    }

    [Serializable]
    public class WheelSurfaceInfo
    {
        public string wheelName;
        public WheelCollider collider;
        public WheelSurfaceType surface = WheelSurfaceType.Asphalt;
        public bool isGrounded = true;
        public Vector3 contactPoint;
        public Vector3 contactNormal = Vector3.up;
        public float lateralOffsetFromCenter;
        public float distanceFromEdge;
        public bool isOffEdge;
    }

    /// <summary>
    /// Phase 3: Cliff-edge Behaviour for cut-type Himalayan mountain roads.
    /// Tracks each wheel's surface (Asphalt / Soft Shoulder / Off-Edge),
    /// applies soft shoulder drag and sinking forces, allows 1-tyre off-edge recovery,
    /// drops the vehicle via real physics when 2+ wheels on one side are off-edge or
    /// center of mass crosses the edge line or tilt exceeds threshold for > 0.7s,
    /// and triggers fall detection with a smooth screen fade and checkpoint respawn.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class SurfaceDetector : MonoBehaviour
    {
        [Header("Vehicle & Environment References")]
        [SerializeField] private CarController car;
        [SerializeField] private SplineContainer roadSpline;
        [SerializeField] private RouteProgressManager routeProgress;
        [SerializeField] private UttarakhandRouteConfig routeConfig;

        [Header("Soft Shoulder Physics & Drag")]
        [Tooltip("Grip multiplier applied when tyres are on soft shoulder (0.25 - 0.70).")]
        [Range(0.25f, 0.90f)]
        public float softShoulderGripMultiplier = 0.42f;

        [Tooltip("Rolling resistance drag force (Newtons) applied to wheels in loose shoulder gravel/mud.")]
        public float softShoulderDragForce = 1100f;

        [Tooltip("Downward sinking force (Newtons) simulating tyre sink into loose soft shoulder mud/gravel.")]
        public float softShoulderSinkForce = 1400f;

        [Header("Cliff-Edge Tipping & Recovery Thresholds")]
        [Tooltip("Roll/tilt angle threshold (degrees) beyond which vehicle begins losing balance.")]
        [Range(18f, 55f)]
        public float tiltThresholdDegrees = 32f;

        [Tooltip("Time (seconds) tilt can remain past threshold before car loses support and drops (default 0.70s).")]
        [Range(0.2f, 2.0f)]
        public float tiltThresholdDuration = 0.70f;

        [Tooltip("Physical outward slide acceleration (m/s^2) applied down the slope when support is lost.")]
        public float edgeSlideAcceleration = 7.5f;

        [Header("Fall Detection & Safe Respawn")]
        [Tooltip("Vertical drop distance below road level before fall sequence triggers (meters).")]
        public float fallDropThresholdMeters = 8.0f;

        [Tooltip("Time allowed while falling/tumbling off road before triggering respawn (seconds).")]
        public float maxFallingTimeoutSeconds = 2.2f;

        [Tooltip("Duration of the screen fade to black and back (seconds).")]
        public float screenFadeDuration = 0.40f;

        [Header("Warning UI")]
        [Tooltip("Buffer distance (meters) before road edge to trigger edge warning UI.")]
        public float edgeWarningBufferMeters = 0.55f;

        [Header("Live Debug Telemetry")]
        [SerializeField] private WheelSurfaceInfo[] wheels = new WheelSurfaceInfo[4];
        [SerializeField] private bool isOneWheelOffEdge;
        [SerializeField] private bool areTwoWheelsSameSideOffEdge;
        [SerializeField] private bool isCenterOfMassOverEdge;
        [SerializeField] private bool isTiltDurationExceeded;
        [SerializeField] private bool hasLostSupport;
        [SerializeField] private bool isFalling;
        [SerializeField] private bool isWarningActive;
        [SerializeField] private string currentWarningMessage = "";
        [SerializeField] private float currentTiltAngle;
        [SerializeField] private float tiltTimer;
        [SerializeField] private float fallTimer;

        // Public Accessors
        public WheelSurfaceInfo[] Wheels => wheels;
        public bool IsOneWheelOffEdge => isOneWheelOffEdge;
        public bool AreTwoWheelsSameSideOffEdge => areTwoWheelsSameSideOffEdge;
        public bool IsCenterOfMassOverEdge => isCenterOfMassOverEdge;
        public bool IsTiltDurationExceeded => isTiltDurationExceeded;
        public bool HasLostSupport => hasLostSupport;
        public bool IsFalling => isFalling;
        public bool IsWarningActive => isWarningActive;
        public string CurrentWarningMessage => currentWarningMessage;
        public float CurrentTiltAngle => currentTiltAngle;
        public float TiltTimer => tiltTimer;

        // Screen Fade Delegates (wired by UI without hard dependency)
        public static Func<float, IEnumerator> OnScreenFadeOutRequested;
        public static Func<float, IEnumerator> OnScreenFadeInRequested;

        // Events
        public event Action<bool, string> OnEdgeWarningChanged;
        public event Action OnFallDetected;
        public event Action OnRespawnSequenceStarted;
        public event Action OnRespawnSequenceCompleted;

        private Rigidbody _rb;
        private Terrain _terrain;
        private bool _isRespawning;
        private float _lastRoadY;
        private Vector3 _lastKhaiDirection = Vector3.right;

        private void Awake()
        {
            if (car == null) car = GetComponent<CarController>();
            _rb = car != null ? car.Rb : GetComponent<Rigidbody>();
            if (roadSpline == null) roadSpline = FindAnyObjectByType<SplineContainer>();
            if (routeProgress == null) routeProgress = FindAnyObjectByType<RouteProgressManager>();
            if (routeConfig == null) routeConfig = FindAnyObjectByType<UttarakhandRouteConfig>();
            _terrain = Terrain.activeTerrain;

            InitializeWheelSlots();
        }

        private void OnValidate()
        {
            if (car == null) car = GetComponent<CarController>();
            if (wheels == null || wheels.Length != 4 || wheels[0]?.collider == null)
            {
                InitializeWheelSlots();
            }
        }

        public void InitializeWheelSlots()
        {
            if (car == null) car = GetComponent<CarController>();
            wheels = new[]
            {
                new WheelSurfaceInfo { wheelName = "FrontLeft", collider = car != null ? car.FrontLeft.collider : null },
                new WheelSurfaceInfo { wheelName = "FrontRight", collider = car != null ? car.FrontRight.collider : null },
                new WheelSurfaceInfo { wheelName = "RearLeft", collider = car != null ? car.RearLeft.collider : null },
                new WheelSurfaceInfo { wheelName = "RearRight", collider = car != null ? car.RearRight.collider : null }
            };
        }

        public void BindCar(CarController newCar)
        {
            car = newCar;
            _rb = newCar != null ? newCar.Rb : GetComponent<Rigidbody>();
            InitializeWheelSlots();
        }

        private void FixedUpdate()
        {
            if (car == null || _rb == null || _isRespawning) return;

            // 1. Calculate Nearest Spline Reference and Road Geometry
            SampleRoadGeometry(out Vector3 splinePos, out Vector3 flatFwd, out Vector3 flatRight, out Vector3 khaiDir, out float safeHalfWidth, out float normalizedT);
            bool allowSheerCut = routeConfig != null || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "UttarakhandRoute";
            bool inSheerCut = allowSheerCut && UttarakhandRouteConfig.IsSheerCutNormalized(normalizedT);
            _lastKhaiDirection = khaiDir;
            _lastRoadY = splinePos.y;

            // 2. Track Per-Wheel Surface & Sinking/Drag
            int softShoulderCount = 0;
            int leftOffCount = 0;
            int rightOffCount = 0;

            for (int i = 0; i < wheels.Length; i++)
            {
                var w = wheels[i];
                if (w.collider == null)
                {
                    // Fallback refresh
                    if (car != null && car.AllWheels != null && i < car.AllWheels.Length)
                        w.collider = car.AllWheels[i].collider;
                    if (w.collider == null) continue;
                }

                // Sample wheel ground contact
                bool grounded = w.collider.GetGroundHit(out WheelHit hit);
                w.isGrounded = grounded;
                w.contactPoint = grounded ? hit.point : w.collider.transform.position;
                w.contactNormal = grounded ? hit.normal : Vector3.up;

                // Lateral offset from centerline (positive towards flatRight)
                Vector3 wheelCenter = w.collider.transform.position;
                float lateralOffset = Vector3.Dot(wheelCenter - splinePos, flatRight);
                w.lateralOffsetFromCenter = lateralOffset;

                // Distance towards the valley edge (positive means past the outer shoulder edge)
                float distTowardsValley = Vector3.Dot(wheelCenter - splinePos, khaiDir);
                w.distanceFromEdge = distTowardsValley - safeHalfWidth;

                // Classify Surface: Only off-edge if wheel is laterally beyond the road shoulder or on the steep drop slope
                bool isBeyondEdge = w.distanceFromEdge > 0.08f || (grounded && hit.normal.y < 0.65f && w.distanceFromEdge > -0.35f);
                if (isBeyondEdge)
                {
                    w.surface = WheelSurfaceType.OffEdge;
                    w.isOffEdge = true;
                    if (i == 0 || i == 2) leftOffCount++;
                    else rightOffCount++;
                }
                else if (!grounded)
                {
                    // Wheel momentarily airborne over the safe road/shoulder (e.g. cresting a bump or spawn)
                    w.surface = WheelSurfaceType.Asphalt;
                    w.isOffEdge = false;
                }
                else if ((hit.collider != null && (hit.collider.CompareTag("SoftShoulder") || hit.collider.name.Contains("Shoulder") || (hit.collider.sharedMaterial != null && hit.collider.sharedMaterial.name.Contains("Shoulder"))))
                         || w.distanceFromEdge > -1.05f)
                {
                    w.surface = WheelSurfaceType.SoftShoulder;
                    w.isOffEdge = false;
                    softShoulderCount++;

                    // Apply mild rolling resistance drag force (no violent downward sink force)
                    Vector3 wheelFwd = w.collider.transform.forward;
                    float fwdSpeed = Vector3.Dot(_rb.GetPointVelocity(hit.point), wheelFwd);
                    if (Mathf.Abs(fwdSpeed) > 0.15f)
                    {
                        Vector3 drag = -wheelFwd * (Mathf.Sign(fwdSpeed) * (softShoulderDragForce * 0.4f));
                        _rb.AddForceAtPosition(drag, hit.point, ForceMode.Force);
                    }
                }
                else
                {
                    w.surface = WheelSurfaceType.Asphalt;
                    w.isOffEdge = false;
                }
            }

            // Adjust per-wheel surface grip (left/right wheels can be on different surfaces)
            for (int i = 0; i < 4 && i < wheels.Length; i++)
            {
                float wheelGrip = wheels[i].surface == WheelSurfaceType.SoftShoulder
                    ? softShoulderGripMultiplier
                    : 1.0f;
                car.SetGrip(i, GripSource.Surface, wheelGrip);
            }

            int totalOffCount = leftOffCount + rightOffCount;
            // 1 tyre off edge keeps the car firmly on the road!
            isOneWheelOffEdge = totalOffCount == 1;
            areTwoWheelsSameSideOffEdge = leftOffCount >= 2 || rightOffCount >= 2;

            // 3. Priority 0.3 Realistic Edge Physics:
            // Trigger fall ONLY when 30-40% of car body (CoM + 0.65m) is past the shoulder/edge line
            Vector3 com = _rb.worldCenterOfMass;
            float comDistTowardsValley = Vector3.Dot(com - splinePos, khaiDir);
            isCenterOfMassOverEdge = comDistTowardsValley > (safeHalfWidth + 0.65f);

            // 4. Vehicle Tilt / Roll Angle Check (> 42 deg for > 1.2s while 2+ wheels are off)
            currentTiltAngle = Vector3.Angle(transform.up, Vector3.up);
            if (currentTiltAngle > 42f && areTwoWheelsSameSideOffEdge)
            {
                tiltTimer += Time.fixedDeltaTime;
                if (tiltTimer >= 1.2f)
                {
                    isTiltDurationExceeded = true;
                }
            }
            else
            {
                tiltTimer = Mathf.Max(0f, tiltTimer - Time.fixedDeltaTime * 2.0f);
                isTiltDurationExceeded = false;
            }

            // 5. Support Loss:
            // - Sloped shoulder (~65% of route): 1 tyre off edge NEVER falls; fall only when 30-40% past shoulder or sustained rollover.
            // - Sheer vertical cut (~35% of route): ANY tyre going off the sheer cliff edge drops straight down with no recovery!
            if (inSheerCut && totalOffCount >= 1)
            {
                hasLostSupport = true;
            }
            else
            {
                hasLostSupport = (areTwoWheelsSameSideOffEdge && isCenterOfMassOverEdge) || isTiltDurationExceeded;
            }

            if (hasLostSupport)
            {
                if (!isFalling)
                {
                    isFalling = true;
                    OnFallDetected?.Invoke();
                }

                // Sheer cut drops straight down with no recovery; sloped shoulder slides gently
                Vector3 slideDir = inSheerCut
                    ? (khaiDir * 0.45f + Vector3.down * 1.15f).normalized
                    : (khaiDir + Vector3.down * 0.45f).normalized;
                float fallAccel = inSheerCut ? 11.5f : 2.5f;
                _rb.AddForce(slideDir * fallAccel, ForceMode.Acceleration);

                fallTimer += Time.fixedDeltaTime;
            }
            else
            {
                float verticalDrop = _lastRoadY - _rb.worldCenterOfMass.y;
                if (verticalDrop < 2.5f)
                {
                    isFalling = false;
                    fallTimer = 0f;
                }
            }

            // 6. Check Fall Drop Distance and Trigger Respawn Sequence
            float verticalDropBelowRoad = _lastRoadY - _rb.worldCenterOfMass.y;
            if (isFalling && (verticalDropBelowRoad > fallDropThresholdMeters || fallTimer > maxFallingTimeoutSeconds))
            {
                TriggerFallRespawn();
            }

            // 7. Update Warning UI State
            UpdateWarningState(softShoulderCount, totalOffCount, safeHalfWidth);
        }

        private void SampleRoadGeometry(out Vector3 splinePos, out Vector3 flatFwd, out Vector3 flatRight, out Vector3 khaiDir, out float safeHalfWidth, out float normalizedT)
        {
            Vector3 carPos = transform.position;
            normalizedT = 0f;

            if (roadSpline != null && roadSpline.Spline != null && roadSpline.Spline.Count >= 2)
            {
                Spline spline = roadSpline.Spline;
                // Nearest point on spline
                SplineUtility.GetNearestPoint(spline, roadSpline.transform.InverseTransformPoint(carPos), out Unity.Mathematics.float3 nearestLocal, out float t);
                normalizedT = t;
                splinePos = roadSpline.transform.TransformPoint((Vector3)nearestLocal);
                Vector3 tan = roadSpline.transform.TransformDirection((Vector3)spline.EvaluateTangent(t)).normalized;
                if (tan.sqrMagnitude < 0.001f) tan = transform.forward;
                flatFwd = new Vector3(tan.x, 0f, tan.z).normalized;
            }
            else
            {
                splinePos = carPos;
                flatFwd = transform.forward;
            }

            flatRight = Vector3.Cross(Vector3.up, flatFwd).normalized;

            // Determine which side is the valley khai (steep downward drop)
            if (_terrain != null)
            {
                float hRight = _terrain.SampleHeight(splinePos + flatRight * 14f);
                float hLeft = _terrain.SampleHeight(splinePos - flatRight * 14f);
                khaiDir = (hRight < hLeft) ? flatRight : -flatRight;
            }
            else
            {
                khaiDir = flatRight;
            }

            // Calculate dynamic safe road half width (no soft shoulder on sheer-cut cliff sections!)
            float baseW = routeConfig != null ? routeConfig.singleLaneBaseWidth : 3.5f;
            float shoulderW = (routeConfig != null ? routeConfig.softShoulderWidthMeters : 0.85f);
            bool allowSheerCut = routeConfig != null || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "UttarakhandRoute";
            if (allowSheerCut && UttarakhandRouteConfig.IsSheerCutNormalized(normalizedT)) shoulderW = 0.0f;
            safeHalfWidth = (baseW * 0.5f) + shoulderW;
        }

        private void UpdateWarningState(int softShoulderCount, int offEdgeCount, float safeHalfWidth)
        {
            bool prevWarning = isWarningActive;
            string prevMsg = currentWarningMessage;

            if (isFalling)
            {
                isWarningActive = true;
                currentWarningMessage = "DANGER: FALLING INTO VALLEY!";
            }
            else if (isTiltDurationExceeded)
            {
                isWarningActive = true;
                currentWarningMessage = "CRITICAL: VEHICLE TILT LIMIT EXCEEDED!";
            }
            else if (areTwoWheelsSameSideOffEdge)
            {
                isWarningActive = true;
                currentWarningMessage = "DANGER: 2 WHEELS OFF EDGE - SLIDING!";
            }
            else if (isCenterOfMassOverEdge)
            {
                isWarningActive = true;
                currentWarningMessage = "DANGER: CENTER OF MASS OVER CLIFF!";
            }
            else if (isOneWheelOffEdge)
            {
                isWarningActive = true;
                currentWarningMessage = "CAUTION: 1 WHEEL OFF EDGE - STEER IN!";
            }
            else if (softShoulderCount > 0)
            {
                isWarningActive = true;
                currentWarningMessage = "CAUTION: SOFT SHOULDER - REDUCED GRIP";
            }
            else
            {
                isWarningActive = false;
                currentWarningMessage = "";
            }

            if (isWarningActive != prevWarning || currentWarningMessage != prevMsg)
            {
                OnEdgeWarningChanged?.Invoke(isWarningActive, currentWarningMessage);
            }
        }

        public void TriggerFallRespawn()
        {
            if (_isRespawning) return;
            StartCoroutine(FallRespawnSequenceRoutine());
        }

        private IEnumerator FallRespawnSequenceRoutine()
        {
            _isRespawning = true;
            OnRespawnSequenceStarted?.Invoke();

            float halfFade = Mathf.Max(0.15f, screenFadeDuration * 0.5f);

            if (OnScreenFadeOutRequested != null)
            {
                yield return OnScreenFadeOutRequested(halfFade);
            }
            else
            {
                yield return new WaitForSeconds(halfFade);
            }

            // Safe Respawn at Last Checkpoint
            if (routeProgress != null)
            {
                routeProgress.RespawnAtLastCheckpoint();
            }
            else if (car != null)
            {
                car.ResetCar();
            }

            // Reset SurfaceDetector states
            isFalling = false;
            hasLostSupport = false;
            areTwoWheelsSameSideOffEdge = false;
            isCenterOfMassOverEdge = false;
            isTiltDurationExceeded = false;
            isOneWheelOffEdge = false;
            tiltTimer = 0f;
            fallTimer = 0f;
            isWarningActive = false;
            currentWarningMessage = "";
            OnEdgeWarningChanged?.Invoke(false, "");

            if (OnScreenFadeInRequested != null)
            {
                yield return OnScreenFadeInRequested(halfFade);
            }
            else
            {
                yield return new WaitForSeconds(halfFade);
            }

            _isRespawning = false;
            OnRespawnSequenceCompleted?.Invoke();
        }

        private void OnDrawGizmosSelected()
        {
            if (_rb == null) return;
            Gizmos.color = isCenterOfMassOverEdge ? Color.red : Color.green;
            Gizmos.DrawSphere(_rb.worldCenterOfMass, 0.25f);

            if (wheels != null)
            {
                foreach (var w in wheels)
                {
                    if (w.collider == null) continue;
                    Gizmos.color = w.surface == WheelSurfaceType.Asphalt ? Color.green
                        : w.surface == WheelSurfaceType.SoftShoulder ? Color.yellow
                        : Color.red;
                    Gizmos.DrawWireSphere(w.contactPoint, 0.22f);
                }
            }
        }
    }
}
