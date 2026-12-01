using System;
using HillDrive.Vehicle;
using UnityEngine;
using UnityEngine.Splines;

namespace HillDrive.Gameplay.Traffic
{
    public enum TrafficState
    {
        Driving,            // Cruising along spline on single lane
        DetectOncoming,     // Detected oncoming car, beginning braking
        BrakingAndStopping, // Smoothly coming to a complete stop
        HonkingAndWarning,  // Honking mountain horn, flashing dippers, showing overhead UI
        DecidingYield,      // Evaluating pluggable yield decision rule
        ReversingToBay,     // Carefully driving in reverse along spline towards nearest passing bay
        TuckingIntoBay,     // Steering laterally into the hillside shoulder of the bay
        WaitingInBay,       // Parked in bay waiting for player / oncoming car to pass
        ResumingDrive       // Steering back onto centerline and resuming journey
    }

    /// <summary>
    /// Autonomous AI vehicle designed for narrow single-lane Himalayan mountain roads.
    /// Operates a comprehensive state machine: drives along centerline, detects oncoming vehicles,
    /// brakes to a stop, honks, yields by reversing to the nearest precomputed passing bay,
    /// tucks into the hillside, waits for the player to squeeze past, and resumes.
    /// </summary>
    public class SingleLaneTrafficCar : MonoBehaviour
    {
        [Header("Spline & Route References")]
        [SerializeField] private SplineContainer roadSpline;
        [SerializeField] private PassingBayRegistry bayRegistry;
        [SerializeField] private Transform playerCar;

        [Header("Traffic Navigation & Speed")]
        [Tooltip("+1 for uphill (increasing spline distance), -1 for downhill (decreasing spline distance)")]
        [SerializeField] private int travelDirection = -1;
        [SerializeField] private float cruiseSpeedMs = 7.5f;       // ~27 km/h
        [SerializeField] private float reverseSpeedMs = 2.4f;      // ~8.6 km/h (careful reverse)
        [SerializeField] private float brakeDeceleration = 12.0f;  // m/s^2
        [SerializeField] private float accelerationRate = 4.5f;    // m/s^2

        [Header("Proximity & Collision Detection")]
        [SerializeField] private float detectionDistance = 15.0f;  // Detect player 10-15m away
        [SerializeField] private float stopDistanceBuffer = 9.0f;  // Standoff distance when stopped
        [SerializeField] private float rearCheckDistance = 7.5f;   // Lookbehind distance when reversing
        [SerializeField] private LayerMask obstacleLayerMask = ~0; // Vehicle and player layers

        [Header("Passing Bay Tucking & Maneuvering")]
        [SerializeField] private float passingBayTuckOffset = 1.45f; // Lateral distance towards hillside
        [SerializeField] private float tuckLerpSpeed = 2.2f;

        [Header("Yielding & Deadlock Prevention")]
        [SerializeField] private YieldRuleType yieldRuleType = YieldRuleType.AiAlwaysYields;
        [SerializeField] private float honkDuration = 1.4f;
        [SerializeField] private float maxStateTimeout = 25.0f;

        [Header("Visuals, Audio & UI")]
        [SerializeField] private AudioSource hornAudio;
        [SerializeField] private Transform[] wheelVisuals;
        [SerializeField] private Renderer[] headlightDippers;

        // Runtime State
        public TrafficState CurrentState { get; private set; } = TrafficState.Driving;
        public int TravelDirection => travelDirection;
        public float DistanceAlongSpline => _distanceAlongSpline;
        public float CurrentSpeedMs => _currentSpeedMs;
        public PassingBay TargetBay => _targetBay;

        private float _distanceAlongSpline;
        private float _totalLength;
        private float _currentSpeedMs;
        private float _currentLateralOffset;
        private float _targetLateralOffset;
        private float _headingYawDeg;
        private float _stateTimer;
        private PassingBay _targetBay;
        private GameObject _blockingObstacle;
        private IYieldDecisionPolicy _yieldPolicy;
        private MaterialPropertyBlock _dipperPropBlock;
        private bool _lastDipperLit;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            var rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var existingBillboards = GetComponentsInChildren<OverheadTrafficBillboard>(true);
            for (int i = 0; i < existingBillboards.Length; i++)
            {
                if (existingBillboards[i] != null)
                {
                    if (Application.isPlaying) Destroy(existingBillboards[i].gameObject);
                    else DestroyImmediate(existingBillboards[i].gameObject);
                }
            }

            _yieldPolicy = YieldPolicyFactory.CreatePolicy(yieldRuleType);
            _dipperPropBlock = new MaterialPropertyBlock();
            AutoWireComponents();
        }

        private void OnEnable()
        {
            CarEffectsController.OnPlayerHornHonked += HandlePlayerHornHonked;
        }

        private void OnDisable()
        {
            CarEffectsController.OnPlayerHornHonked -= HandlePlayerHornHonked;
        }

        private void HandlePlayerHornHonked()
        {
            if (playerCar == null || !gameObject.activeInHierarchy) return;

            float dist = Vector3.Distance(transform.position, playerCar.position);
            if (dist < 45f)
            {
                // Mountain courtesy: acknowledge player's horn with short dipper flash & horn chirp
                UpdateHeadlightDipper(true);
                PlayHornSound(0.65f);
            }
        }

        public void AutoWireComponents()
        {
            if (wheelVisuals == null || wheelVisuals.Length == 0)
            {
                var wheels = new System.Collections.Generic.List<Transform>();
                foreach (var t in GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Wheel", StringComparison.OrdinalIgnoreCase) >= 0 && t != transform)
                    {
                        wheels.Add(t);
                    }
                }
                wheelVisuals = wheels.ToArray();
            }

            if (headlightDippers == null || headlightDippers.Length == 0)
            {
                var lights = new System.Collections.Generic.List<Renderer>();
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.IndexOf("Headlight", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        lights.Add(r);
                    }
                }
                headlightDippers = lights.ToArray();
            }

            if (hornAudio == null)
            {
                hornAudio = GetComponentInChildren<AudioSource>();
            }
        }

        private void Start()
        {
            EnsureDependencies();
        }

        private IYieldDecisionPolicy SafeYieldPolicy
        {
            get
            {
                if (_yieldPolicy == null) _yieldPolicy = YieldPolicyFactory.CreatePolicy(yieldRuleType);
                return _yieldPolicy;
            }
        }

        public void SetYieldPolicy(IYieldDecisionPolicy policy)
        {
            _yieldPolicy = policy ?? YieldPolicyFactory.CreatePolicy(yieldRuleType);
        }

        public void Configure(
            SplineContainer spline,
            PassingBayRegistry registry,
            Transform player,
            float startNormalizedT,
            int direction,
            float speedMs,
            AudioSource horn)
        {
            roadSpline = spline;
            bayRegistry = registry;
            playerCar = player;
            travelDirection = (direction >= 0) ? 1 : -1;
            cruiseSpeedMs = speedMs;
            _currentSpeedMs = speedMs;
            hornAudio = horn;

            EnsureDependencies();
            if (_totalLength > 1f)
            {
                _distanceAlongSpline = Mathf.Clamp01(startNormalizedT) * _totalLength;
                AlignTransformToSpline(0f);
            }
        }

        private void EnsureDependencies()
        {
            if (roadSpline == null) roadSpline = FindAnyObjectByType<SplineContainer>();
            if (bayRegistry == null) bayRegistry = FindAnyObjectByType<PassingBayRegistry>();
            if (playerCar == null)
            {
                var playerComp = FindAnyObjectByType<CarController>();
                if (playerComp != null) playerCar = playerComp.transform;
            }

            if (roadSpline != null && roadSpline.Spline != null)
            {
                _totalLength = Mathf.Max(1f, roadSpline.Spline.GetLength());
            }
        }

        private void Update()
        {
            if (roadSpline == null || roadSpline.Spline == null || _totalLength <= 1f) return;
            if (playerCar == null)
            {
                var p = FindAnyObjectByType<CarController>();
                if (p != null) playerCar = p.transform;
            }

            _stateTimer += Time.deltaTime;

            switch (CurrentState)
            {
                case TrafficState.Driving:
                    UpdateDriving();
                    break;
                case TrafficState.DetectOncoming:
                    UpdateDetectOncoming();
                    break;
                case TrafficState.BrakingAndStopping:
                    UpdateBrakingAndStopping();
                    break;
                case TrafficState.HonkingAndWarning:
                    UpdateHonkingAndWarning();
                    break;
                case TrafficState.DecidingYield:
                    UpdateDecidingYield();
                    break;
                case TrafficState.ReversingToBay:
                    UpdateReversingToBay();
                    break;
                case TrafficState.TuckingIntoBay:
                    UpdateTuckingIntoBay();
                    break;
                case TrafficState.WaitingInBay:
                    UpdateWaitingInBay();
                    break;
                case TrafficState.ResumingDrive:
                    UpdateResumingDrive();
                    break;
            }

            UpdateWheelVisuals();
        }

        #region State Machine Implementations

        private void UpdateDriving()
        {
            // If player is nearby but laterally clear (wide section or pulled to shoulder), hug edge and pass naturally
            bool playerPassingSide = IsPlayerLaterallyClear(out float passOffset);
            _targetLateralOffset = playerPassingSide ? passOffset : 0f;

            // Accelerate towards cruise speed (slightly slower when passing)
            float desiredSpeed = playerPassingSide ? Mathf.Min(cruiseSpeedMs, 5.0f) : cruiseSpeedMs;
            _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, desiredSpeed, accelerationRate * Time.deltaTime);
            _distanceAlongSpline += travelDirection * _currentSpeedMs * Time.deltaTime;

            // Only steer laterally in proportion to forward wheel motion (never slide sideways)
            StepLateralWithMotion(_targetLateralOffset, _currentSpeedMs, +1f);

            WrapSplineDistance();
            AlignTransformToSpline(_currentLateralOffset);

            // Check for blocking oncoming obstacles ahead (10-15m)
            if (!playerPassingSide && CheckObstacleAhead(out GameObject obstacle, out float distToObs))
            {
                _blockingObstacle = obstacle;
                // Same-direction car behind another car just matches speed instead of reversing
                if (travelDirection > 0 && playerCar != null && obstacle == playerCar.gameObject)
                {
                    _currentSpeedMs = Mathf.Min(_currentSpeedMs, 2.0f);
                }
                else
                {
                    TransitionToState(TrafficState.DetectOncoming);
                }
            }
        }

        private void StepLateralWithMotion(float targetLat, float speedMs, float travelSign)
        {
            float absSpeed = Mathf.Abs(speedMs);
            if (absSpeed < 0.15f)
            {
                _headingYawDeg = Mathf.MoveTowards(_headingYawDeg, 0f, 35f * Time.deltaTime);
                return;
            }

            float prevLat = _currentLateralOffset;
            float maxStep = absSpeed * 0.42f * Time.deltaTime;
            _currentLateralOffset = Mathf.MoveTowards(_currentLateralOffset, targetLat, maxStep);
            float deltaLat = _currentLateralOffset - prevLat;
            float targetYaw = Mathf.Clamp((deltaLat / Mathf.Max(0.001f, absSpeed * Time.deltaTime)) * 22f * travelSign, -22f, 22f);
            _headingYawDeg = Mathf.MoveTowards(_headingYawDeg, targetYaw, 65f * Time.deltaTime);
        }

        private bool IsPlayerLaterallyClear(out float passOffset)
        {
            passOffset = 0f;
            if (playerCar == null) return false;
            float dist = Vector3.Distance(transform.position, playerCar.position);
            if (dist > 28f) return false;

            Vector3 toPlayer = playerCar.position - transform.position;
            float fwdDot = Vector3.Dot(toPlayer, transform.forward);
            if (fwdDot < -2f) return false;

            float latDot = Vector3.Dot(toPlayer, transform.right);
            if (Mathf.Abs(latDot) >= 2.15f)
            {
                // Player has left room on the opposite side; steer gently away from player
                passOffset = latDot > 0f ? -1.1f : 1.1f;
                return true;
            }
            return false;
        }

        private void UpdateDetectOncoming()
        {
            // Transition directly to smooth braking
            TransitionToState(TrafficState.BrakingAndStopping);
        }

        private void UpdateBrakingAndStopping()
        {
            // If lane is already clear (player pulled to edge or passed), resume immediately
            if (CheckPlayerHasPassed())
            {
                TransitionToState(TrafficState.Driving);
                return;
            }

            // Smoothly decelerate to zero
            _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, 0f, brakeDeceleration * Time.deltaTime);
            _distanceAlongSpline += travelDirection * _currentSpeedMs * Time.deltaTime;

            WrapSplineDistance();
            AlignTransformToSpline(_currentLateralOffset);

            if (_currentSpeedMs <= 0.05f)
            {
                _currentSpeedMs = 0f;
                TransitionToState(TrafficState.HonkingAndWarning);
            }
        }

        private void UpdateHonkingAndWarning()
        {
            // Flash headlights & billboard horn icon
            UpdateHeadlightDipper(true);

            if (_stateTimer >= honkDuration)
            {
                UpdateHeadlightDipper(false);
                TransitionToState(TrafficState.DecidingYield);
            }
        }

        private void UpdateDecidingYield()
        {
            // Pluggable yield policy evaluation
            float grade = EstimateSplineGrade(_distanceAlongSpline);
            float distThis = 20f;
            float distOther = 20f;

            if (bayRegistry != null)
            {
                PassingBay bay = bayRegistry.FindNearestBayBehind(_distanceAlongSpline, travelDirection);
                distThis = Mathf.Abs(bay.distanceAlongSpline - _distanceAlongSpline);
            }

            YieldDecision decision = SafeYieldPolicy.DecideYield(this, _blockingObstacle, grade, distThis, distOther);

            if (decision == YieldDecision.ThisVehicleYields)
            {
                PassingBay currentBay = default;
                bool alreadyInBay = false;
                if (bayRegistry != null)
                {
                    alreadyInBay = bayRegistry.IsInsidePassingBay(_distanceAlongSpline, out currentBay);
                }

                if (alreadyInBay)
                {
                    _targetBay = currentBay;
                    TransitionToState(TrafficState.TuckingIntoBay);
                }
                else
                {
                    if (bayRegistry != null)
                    {
                        _targetBay = bayRegistry.FindNearestBayBehind(_distanceAlongSpline, travelDirection);
                    }
                    TransitionToState(TrafficState.ReversingToBay);
                }
            }
            else
            {
                // If not yielding (or standoff timeout): wait for other vehicle
                TransitionToState(TrafficState.WaitingInBay);
            }
        }

        private void UpdateReversingToBay()
        {
            if (CheckPlayerHasPassed())
            {
                _currentSpeedMs = 0f;
                TransitionToState(TrafficState.ResumingDrive);
                return;
            }

            // Check for a secondary car behind us while reversing
            if (CheckObstacleBehind(out SingleLaneTrafficCar rearTrafficCar))
            {
                rearTrafficCar.NotifyYieldCascade(this);
                _currentSpeedMs = 0f;
                TransitionToState(TrafficState.WaitingInBay);
                return;
            }

            // Reverse along spline AND steer naturally into the pullout/shoulder (no sideways sliding!)
            _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, reverseSpeedMs, accelerationRate * Time.deltaTime);
            _distanceAlongSpline -= travelDirection * _currentSpeedMs * Time.deltaTime;

            float bayDist = _targetBay.distanceAlongSpline;
            float distToBay = Mathf.Abs(_distanceAlongSpline - bayDist);
            float desiredLat = distToBay <= 16f ? passingBayTuckOffset : 0.35f;
            StepLateralWithMotion(desiredLat, _currentSpeedMs, -1f);

            WrapSplineDistance();
            AlignTransformToSpline(_currentLateralOffset);

            // Check if we have entered the target passing bay
            bool insideBay = false;
            if (bayRegistry != null)
            {
                insideBay = bayRegistry.IsInsidePassingBay(_distanceAlongSpline, out PassingBay currentBay);
                if (!insideBay && distToBay <= 6.5f)
                {
                    insideBay = true;
                }
            }

            if ((insideBay && Mathf.Abs(_currentLateralOffset - passingBayTuckOffset) <= 0.15f) || _stateTimer >= 8.0f)
            {
                _currentSpeedMs = 0f;
                _headingYawDeg = 0f;
                TransitionToState(TrafficState.WaitingInBay);
            }
        }

        private void UpdateTuckingIntoBay()
        {
            // Creep slowly while steering laterally into bay (never slide sideways at 0 speed!)
            _targetLateralOffset = passingBayTuckOffset;
            float remainingLat = Mathf.Abs(_targetLateralOffset - _currentLateralOffset);
            if (remainingLat > 0.10f && _stateTimer < 4.0f)
            {
                _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, 1.8f, accelerationRate * Time.deltaTime);
                _distanceAlongSpline -= travelDirection * _currentSpeedMs * Time.deltaTime;
                StepLateralWithMotion(_targetLateralOffset, _currentSpeedMs, -1f);
                WrapSplineDistance();
            }
            else
            {
                _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, 0f, brakeDeceleration * Time.deltaTime);
                _headingYawDeg = Mathf.MoveTowards(_headingYawDeg, 0f, 45f * Time.deltaTime);
            }

            AlignTransformToSpline(_currentLateralOffset);

            if (remainingLat <= 0.12f || _stateTimer >= 4.0f)
            {
                _currentSpeedMs = 0f;
                _headingYawDeg = 0f;
                TransitionToState(TrafficState.WaitingInBay);
            }
        }

        private void UpdateWaitingInBay()
        {
            _currentSpeedMs = 0f;
            _headingYawDeg = Mathf.MoveTowards(_headingYawDeg, 0f, 60f * Time.deltaTime);
            AlignTransformToSpline(_currentLateralOffset);

            bool hasPassed = CheckPlayerHasPassed();

            // Anti-deadlock guard: 5.5s max wait so traffic never freezes permanently
            if (hasPassed || _stateTimer >= 5.5f)
            {
                PlayHornSound(0.55f);
                TransitionToState(TrafficState.ResumingDrive);
            }
        }

        private void UpdateResumingDrive()
        {
            // Drive forward and steer smoothly back onto centerline
            _targetLateralOffset = 0f;
            _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, cruiseSpeedMs * 0.70f, accelerationRate * Time.deltaTime);
            _distanceAlongSpline += travelDirection * _currentSpeedMs * Time.deltaTime;

            StepLateralWithMotion(0f, _currentSpeedMs, +1f);

            WrapSplineDistance();
            AlignTransformToSpline(_currentLateralOffset);

            if (Mathf.Abs(_currentLateralOffset) <= 0.12f)
            {
                _currentLateralOffset = 0f;
                _headingYawDeg = 0f;
                TransitionToState(TrafficState.Driving);
            }
        }

        private void TransitionToState(TrafficState newState)
        {
            CurrentState = newState;
            _stateTimer = 0f;

            if (newState == TrafficState.HonkingAndWarning)
            {
                PlayHornSound(1.0f);
            }
        }

        #endregion

        #region Collision & Passing Detection

        public void NotifyYieldCascade(SingleLaneTrafficCar frontReversingCar)
        {
            if (CurrentState == TrafficState.Driving || CurrentState == TrafficState.BrakingAndStopping)
            {
                Debug.Log($"[SingleLaneTrafficCar] {name} received yield cascade from {frontReversingCar.name}; initiating reverse to bay.");
                if (bayRegistry != null)
                {
                    _targetBay = bayRegistry.FindNearestBayBehind(_distanceAlongSpline, travelDirection);
                }
                TransitionToState(TrafficState.ReversingToBay);
            }
        }

        private bool CheckObstacleAhead(out GameObject obstacle, out float dist)
        {
            obstacle = null;
            dist = float.MaxValue;

            // 1. Check direct distance and lateral clearance against player
            if (playerCar != null)
            {
                Vector3 toPlayer = playerCar.position - transform.position;
                float forwardDist = Vector3.Dot(transform.forward, toPlayer);
                float lateralDist = Mathf.Abs(Vector3.Dot(transform.right, toPlayer));

                // Player is ahead of us along our travel path
                if (forwardDist > 0f && forwardDist < detectionDistance)
                {
                    // Priority 0.1 Passing Rule: If player has pulled over to the shoulder/edge (offset >= 1.85m),
                    // the lane is clear for oncoming traffic to pass!
                    if (lateralDist < 1.85f)
                    {
                        obstacle = playerCar.gameObject;
                        dist = forwardDist;
                        return true;
                    }
                }
            }

            // 2. Forward SphereCast to detect any other vehicle colliders
            Vector3 origin = transform.position + transform.forward * 2.2f + Vector3.up * 0.85f;
            float castRange = detectionDistance - 2.2f;

            RaycastHit[] hits = Physics.SphereCastAll(origin, 1.1f, transform.forward, castRange, obstacleLayerMask, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform)) continue;

                // Ignore road and terrain colliders
                if (hit.collider.GetComponentInParent<Terrain>() != null) continue;
                if (hit.collider.GetComponentInParent<MeshCollider>()?.sharedMesh?.name.Contains("Road") == true) continue;

                // Check lateral offset of the hit obstacle relative to our lane
                Vector3 toHit = hit.point - transform.position;
                float lat = Mathf.Abs(Vector3.Dot(transform.right, toHit));
                if (lat < 1.85f)
                {
                    obstacle = hit.collider.gameObject;
                    dist = hit.distance;
                    return true;
                }
            }

            return false;
        }

        private bool CheckObstacleBehind(out SingleLaneTrafficCar rearCar)
        {
            rearCar = null;
            Vector3 origin = transform.position - transform.forward * 2.2f + Vector3.up * 0.85f;

            if (Physics.SphereCast(origin, 1.25f, -transform.forward, out RaycastHit hit, rearCheckDistance, obstacleLayerMask, QueryTriggerInteraction.Ignore))
            {
                var traffic = hit.collider.GetComponentInParent<SingleLaneTrafficCar>();
                if (traffic != null && traffic != this)
                {
                    rearCar = traffic;
                    return true;
                }
            }
            return false;
        }

        private bool CheckPlayerHasPassed()
        {
            if (playerCar == null) return true;

            Vector3 toPlayer = playerCar.position - transform.position;
            float forwardDot = Vector3.Dot(transform.forward, toPlayer);
            float lateralDist = Mathf.Abs(Vector3.Dot(transform.right, toPlayer));

            // Player has passed us (behind us by > 2m) OR has pulled clear of the lane (lateral >= 1.9m)
            if (forwardDot < -2.5f || (forwardDot < 8.0f && lateralDist >= 1.9f))
            {
                return true;
            }

            return false;
        }

        #endregion

        #region Spline Alignment & Transform Updates

        private void AlignTransformToSpline(float lateralOffset)
        {
            float t = Mathf.Clamp01(_distanceAlongSpline / _totalLength);
            Spline spline = roadSpline.Spline;

            Vector3 localPos = (Vector3)SplineUtility.EvaluatePosition(spline, t);
            Vector3 localTan = (Vector3)SplineUtility.EvaluateTangent(spline, t);

            Vector3 worldPos = roadSpline.transform.TransformPoint(localPos);
            Vector3 worldTan = roadSpline.transform.TransformDirection(localTan).normalized;

            // Travel direction determines heading along spline
            Vector3 forward = (travelDirection >= 0) ? worldTan : -worldTan;
            Vector3 flatFwd = new Vector3(forward.x, 0f, forward.z).normalized;
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;

            Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;

            // Lateral offset direction: towards hillside
            Vector3 hillDir = _targetBay.hillsideDirection;
            if (hillDir.sqrMagnitude < 0.1f)
            {
                hillDir = right;
            }

            Vector3 targetPos = worldPos + hillDir * lateralOffset;

            Vector3 targetRotFwd = flatFwd;
            Vector3 targetRotUp = Vector3.up;

            // Ground snapping: RaycastAll filtering out self, children, and dynamic vehicles
            // This prevents the self-collision feedback loop where cars float into the air!
            RaycastHit[] groundHits = Physics.RaycastAll(targetPos + Vector3.up * 4.0f, Vector3.down, 9.0f, ~0, QueryTriggerInteraction.Ignore);
            RaycastHit bestGroundHit = default;
            bool foundGround = false;
            float closestDist = float.MaxValue;

            for (int i = 0; i < groundHits.Length; i++)
            {
                var gh = groundHits[i];
                if (gh.collider == null) continue;
                if (gh.collider.transform == transform || gh.collider.transform.IsChildOf(transform)) continue;
                if (gh.collider.GetComponentInParent<SingleLaneTrafficCar>() != null || gh.collider.GetComponentInParent<CarController>() != null) continue;

                if (gh.distance < closestDist)
                {
                    closestDist = gh.distance;
                    bestGroundHit = gh;
                    foundGround = true;
                }
            }

            if (foundGround)
            {
                targetPos.y = bestGroundHit.point.y;
                Vector3 normal = bestGroundHit.normal;
                // Clamp normal so car doesn't tilt crazily if touching steep cliff drops
                if (Vector3.Dot(normal, Vector3.up) > 0.60f)
                {
                    targetRotUp = Vector3.Slerp(Vector3.up, normal, 0.85f);
                }
                else
                {
                    targetRotUp = Vector3.up;
                }
                targetRotFwd = Vector3.ProjectOnPlane(forward, targetRotUp).normalized;
            }
            else
            {
                targetPos.y = worldPos.y;
                targetRotUp = Vector3.up;
                targetRotFwd = flatFwd;
            }

            if (targetRotFwd.sqrMagnitude < 0.001f) targetRotFwd = flatFwd;
            Quaternion targetRot = Quaternion.LookRotation(targetRotFwd, targetRotUp);
            if (Mathf.Abs(_headingYawDeg) > 0.1f)
            {
                targetRot *= Quaternion.Euler(0f, _headingYawDeg, 0f);
            }
            transform.SetPositionAndRotation(targetPos, targetRot);
        }

        private float EstimateSplineGrade(float dist)
        {
            if (roadSpline == null || roadSpline.Spline == null) return 0f;
            float t = Mathf.Clamp01(dist / _totalLength);
            Vector3 tan = ((Vector3)SplineUtility.EvaluateTangent(roadSpline.Spline, t)).normalized;
            return tan.y * 100f;
        }

        private void WrapSplineDistance()
        {
            if (_distanceAlongSpline < 2.0f) _distanceAlongSpline = _totalLength - 5.0f;
            else if (_distanceAlongSpline > _totalLength - 2.0f) _distanceAlongSpline = 5.0f;
        }

        private void UpdateWheelVisuals()
        {
            if (wheelVisuals == null || wheelVisuals.Length == 0) return;

            float speedSign = (CurrentState == TrafficState.ReversingToBay) ? -1f : 1f;
            if (Mathf.Abs(_currentSpeedMs) > 0.05f)
            {
                float wheelSpinDeg = (speedSign * _currentSpeedMs / 0.36f) * Mathf.Rad2Deg * Time.deltaTime;
                foreach (var w in wheelVisuals)
                {
                    if (w != null) w.Rotate(Vector3.right, wheelSpinDeg, Space.Self);
                }
            }
        }

        private void PlayHornSound(float volume = 1.0f)
        {
            if (hornAudio != null && hornAudio.clip != null)
            {
                hornAudio.volume = volume;
                hornAudio.PlayOneShot(hornAudio.clip);
            }
        }

        private void UpdateHeadlightDipper(bool flash)
        {
            if (headlightDippers == null || headlightDippers.Length == 0) return;

            bool pulse = flash && (Mathf.FloorToInt(Time.time * 8f) % 2 == 0);
            if (pulse == _lastDipperLit) return;
            _lastDipperLit = pulse;

            if (_dipperPropBlock == null) _dipperPropBlock = new MaterialPropertyBlock();
            _dipperPropBlock.SetColor(EmissionColorId, pulse ? new Color(3.5f, 3.0f, 2.0f) : Color.black);

            foreach (var r in headlightDippers)
            {
                if (r != null)
                {
                    if (r.sharedMaterial != null) r.sharedMaterial.EnableKeyword("_EMISSION");
                    r.SetPropertyBlock(_dipperPropBlock);
                }
            }
        }

        #endregion
    }
}
