using System;
using System.Collections.Generic;
using UnityEngine;

namespace HillDrive.Gameplay.Traffic
{
    public enum KinematicTrafficState
    {
        Cruise,
        DetectOncoming,
        BrakeStop,
        Honk,
        Negotiate,
        ReverseToBay,
        TuckIn,
        WaitForPass,
        ExitBay,
        WaitForPlayerToClear
    }

    /// <summary>
    /// Kinematic spline-following AI vehicle for narrow single-lane mountain roads.
    /// Moves strictly via Rigidbody.MovePosition / MoveRotation in FixedUpdate() using arc-length `s`
    /// and `lateralOffset`. No WheelColliders; wheels spin visually with light fake suspension pitch/roll.
    /// Implements R2 (spline motion), R3 (spline-s detection, braking, honking), and R4 (yield negotiation,
    /// reversing to RoadData passing bays, hillside tuck-in, waiting, and exiting).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class KinematicTrafficAgent : MonoBehaviour
    {
        public static readonly List<KinematicTrafficAgent> ActiveAgents = new List<KinematicTrafficAgent>(16);
        public static event Action<KinematicTrafficAgent, string> OnTrafficAlert;

        [Header("Road & Vehicle Identity")]
        [SerializeField] private RoadData roadData;
        [SerializeField] private TrafficVehicleClass vehicleClass = TrafficVehicleClass.Jeep;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform[] wheelVisuals;
        [SerializeField] private Renderer[] headlightDippers;
        [SerializeField] private AudioSource hornAudio;

        [Header("Kinematic Movement Tuning")]
        [Tooltip("+1 = uphill (s increases), -1 = downhill (s decreases)")]
        [SerializeField] private int travelDirection = -1;
        [SerializeField] private float cruiseSpeedMs = 8.0f;       // ~28.8 km/h
        [SerializeField] private float hairpinMinSpeedMs = 4.2f;  // ~15 km/h on sharp bends
        [SerializeField] private float reverseSpeedMs = 3.0f;     // ~10.8 km/h
        [SerializeField] private float accelerationRate = 4.5f;   // m/s^2
        [SerializeField] private float brakingRate = 10.0f;       // m/s^2
        [SerializeField] private float wheelRadius = 0.38f;
        [SerializeField] private bool loopAtRouteEnds = true;

        [Header("R3/R4 Detection & Yield Tuning")]
        [SerializeField] private float detectDistance = 36f;
        [SerializeField] private float followDistance = 14f;
        [SerializeField] private float passClearanceLateral = 2.25f;
        [SerializeField] private float honkDuration = 1.1f;
        [SerializeField] private float maxBaySearchDistance = 140f;
        [SerializeField] private float maxWaitTimeout = 16.0f;

        [Header("Fake Suspension (Visual Pitch / Roll)")]
        [SerializeField] private float maxRollDegrees = 4.5f;
        [SerializeField] private float maxPitchDegrees = 2.5f;
        [SerializeField] private float suspensionSmooth = 8.0f;

        public KinematicTrafficState CurrentState { get; protected set; } = KinematicTrafficState.Cruise;
        public float S => _s;
        public float LateralOffset => _lateralOffset;
        public float CurrentSpeedMs => _currentSpeedMs;
        public int TravelDirection => travelDirection;
        public TrafficVehicleClass VehicleClass => vehicleClass;

        protected Rigidbody _rb;
        protected float _s;
        protected float _lateralOffset;
        protected float _currentSpeedMs;
        protected float _yawOffsetDeg;

        private float _stateTimer;
        private float _visualPitch;
        private float _visualRoll;
        private Vector3 _visualBaseLocalPos;
        private Quaternion _visualBaseLocalRot;
        private bool _visualBaseCaptured;

        // Shared player state (pushed by EncounterDirector or fallback)
        private Transform _playerTransform;
        private float _playerS = -9999f;
        private float _playerLat;
        private float _playerSpeedMs;
        private bool _hasPlayerState;

        // Current encounter context
        private bool _encounterIsPlayer;
        private KinematicTrafficAgent _encounterOtherAgent;
        private RoadPassingBay _targetBay;
        private MaterialPropertyBlock _dipperPropBlock;
        private bool _dippersLit;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private bool _yieldingToPlayerHorn;

        private void OnEnable()
        {
            if (!ActiveAgents.Contains(this))
                ActiveAgents.Add(this);
            HillDrive.Vehicle.CarEffectsController.OnPlayerHornHonked += HandlePlayerHornHonked;
        }

        private void OnDisable()
        {
            HillDrive.Vehicle.CarEffectsController.OnPlayerHornHonked -= HandlePlayerHornHonked;
            ActiveAgents.Remove(this);
            _yieldingToPlayerHorn = false;
            SetDippers(false);
        }

        private void HandlePlayerHornHonked()
        {
            if (!_hasPlayerState || roadData == null) return;
            if (CurrentState != KinematicTrafficState.Cruise) return;

            bool playerBehindSameDir = (travelDirection > 0 && _playerS < _s && (_s - _playerS) <= 55f)
                || (travelDirection < 0 && _playerS > _s && (_playerS - _s) <= 55f);
            if (!playerBehindSameDir) return;

            _yieldingToPlayerHorn = true;
            _targetBay = FindContainingBay(_s) ?? roadData.FindNearestBay(_s, travelDirection, 0f, 35f, vehicleClass);
            TransitionTo(KinematicTrafficState.TuckIn);
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            if (roadData == null) roadData = FindAnyObjectByType<RoadData>();
            if (visualRoot == null)
            {
                var vm = transform.Find("VisualModel");
                if (vm != null) visualRoot = vm;
            }
            if (visualRoot != null && !_visualBaseCaptured)
            {
                _visualBaseLocalPos = visualRoot.localPosition;
                _visualBaseLocalRot = visualRoot.localRotation;
                _visualBaseCaptured = true;
            }
        }

        public void ConfigureForRoute(RoadData road, float startS, int direction, float speedMs, TrafficVehicleClass vClass)
        {
            roadData = road;
            _s = startS;
            travelDirection = direction >= 0 ? 1 : -1;
            cruiseSpeedMs = speedMs;
            _currentSpeedMs = speedMs;
            _lateralOffset = 0f;
            _yawOffsetDeg = 0f;
            _stateTimer = 0f;
            _targetBay = null;
            _encounterOtherAgent = null;
            _encounterIsPlayer = false;
            _yieldingToPlayerHorn = false;
            vehicleClass = vClass;
            CurrentState = KinematicTrafficState.Cruise;
            SetDippers(false);

            if (roadData != null)
            {
                ComputePoseAtS(_s, _lateralOffset, out Vector3 pos, out Quaternion rot, out _);
                transform.SetPositionAndRotation(pos, rot);
                if (_rb != null)
                {
                    _rb.position = pos;
                    _rb.rotation = rot;
                }
            }
        }

        public void ConfigureVisualsAndAudio(Transform[] wheels, Renderer[] dippers, AudioSource horn)
        {
            if (wheels != null && wheels.Length > 0) wheelVisuals = wheels;
            if (dippers != null && dippers.Length > 0) headlightDippers = dippers;
            if (horn != null) hornAudio = horn;
        }

        public void SetPlayerState(Transform player, float playerS, float playerLat, float playerSpeedMs)
        {
            _playerTransform = player;
            _playerS = playerS;
            _playerLat = playerLat;
            _playerSpeedMs = playerSpeedMs;
            _hasPlayerState = player != null;
        }

        protected virtual void FixedUpdate()
        {
            if (roadData == null || roadData.TotalLength <= 1f) return;

            _stateTimer += Time.fixedDeltaTime;
            TickStateMachine(Time.fixedDeltaTime);

            ComputePoseAtS(_s, _lateralOffset, out Vector3 targetPos, out Quaternion targetRot, out float curvature);
            _rb.MovePosition(targetPos);
            _rb.MoveRotation(targetRot);

            UpdateVisualSuspensionAndWheels(Time.fixedDeltaTime, curvature);
        }

        protected virtual void TickStateMachine(float dt)
        {
            switch (CurrentState)
            {
                case KinematicTrafficState.Cruise:
                    TickCruise(dt);
                    break;
                case KinematicTrafficState.DetectOncoming:
                    if (_stateTimer >= 0.12f)
                        TransitionTo(KinematicTrafficState.BrakeStop);
                    break;
                case KinematicTrafficState.BrakeStop:
                    TickBrakeStop(dt);
                    break;
                case KinematicTrafficState.Honk:
                    TickHonk(dt);
                    break;
                case KinematicTrafficState.Negotiate:
                    TickNegotiate();
                    break;
                case KinematicTrafficState.ReverseToBay:
                    TickReverseToBay(dt);
                    break;
                case KinematicTrafficState.TuckIn:
                    TickTuckIn(dt);
                    break;
                case KinematicTrafficState.WaitForPass:
                    TickWaitForPass();
                    break;
                case KinematicTrafficState.ExitBay:
                    TickExitBay(dt);
                    break;
                case KinematicTrafficState.WaitForPlayerToClear:
                    TickWaitForPlayerToClear();
                    break;
            }
        }

        private void TransitionTo(KinematicTrafficState next)
        {
            CurrentState = next;
            _stateTimer = 0f;

            if (next == KinematicTrafficState.Honk)
            {
                if (hornAudio != null && hornAudio.clip != null)
                {
                    hornAudio.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
                    hornAudio.Play();
                }
                SetDippers(true);
                if (_encounterIsPlayer)
                {
                    OnTrafficAlert?.Invoke(this, "ONCOMING TRAFFIC — PULL TO SHOULDER");
                }
            }
            else if (next != KinematicTrafficState.Negotiate)
            {
                SetDippers(false);
            }
        }

        #region R3: Detection, Braking, Honking

        private void TickCruise(float dt)
        {
            // Look ahead along the spline so buses/trucks decelerate BEFORE entering tight hairpins
            float cNow = roadData.GetCurvatureAtS(_s);
            float c10 = roadData.GetCurvatureAtS(Mathf.Clamp(_s + travelDirection * 10f, 0f, roadData.TotalLength));
            float c22 = roadData.GetCurvatureAtS(Mathf.Clamp(_s + travelDirection * 22f, 0f, roadData.TotalLength));
            float curvature = Mathf.Max(cNow, Mathf.Max(c10, c22));

            bool isHeavy = vehicleClass == TrafficVehicleClass.Bus || vehicleClass == TrafficVehicleClass.Truck;
            float minHairpinSpd = isHeavy ? Mathf.Min(hairpinMinSpeedMs, 2.5f) : Mathf.Min(hairpinMinSpeedMs, 3.2f);
            float curvFactor = Mathf.Clamp01(curvature / 2.6f);
            float targetSpeed = Mathf.Lerp(cruiseSpeedMs, minHairpinSpd, curvFactor);
            float targetLat = 0f;

            // On tight hairpins, swing slightly toward the outer lane to stay clear of the inner cliff wall
            if (curvature > 1.8f)
            {
                Vector3 tanNow = roadData.GetTangentAtS(_s) * travelDirection;
                Vector3 tanAhead = roadData.GetTangentAtS(Mathf.Clamp(_s + travelDirection * 8f, 0f, roadData.TotalLength)) * travelDirection;
                float turnSign = Mathf.Sign(Vector3.Cross(tanNow, tanAhead).y); // +1 right turn (inner right), -1 left turn (inner left)
                if (Mathf.Abs(Vector3.Cross(tanNow, tanAhead).y) > 0.08f)
                {
                    float swing = (isHeavy ? 0.85f : 0.55f) * Mathf.Clamp01((curvature - 1.5f) / 2.0f);
                    // Lateral axis in RoadData is right-hand relative to +S; push away from inner apex
                    targetLat = -turnSign * travelDirection * swing;
                }
            }

            // 1. Check same-direction vehicle ahead (car-following)
            if (FindNearestSameDirectionAhead(out float sameDeltaS, out float sameSpeed))
            {
                if (sameDeltaS < 8.5f) targetSpeed = 0f;
                else if (sameDeltaS < followDistance) targetSpeed = Mathf.Min(targetSpeed, sameSpeed * 0.9f);
            }

            // 2. Check oncoming threats along `s`
            if (FindNearestOncoming(out bool isPlayer, out KinematicTrafficAgent otherAi, out float deltaS, out float otherLat))
            {
                if (IsLaterallyClear(otherLat, _lateralOffset))
                {
                    // Oncoming pulled aside -> edge slightly opposite and pass slowly
                    float awaySign = Mathf.Abs(otherLat) > 0.2f ? -Mathf.Sign(otherLat) : 0f;
                    targetLat = awaySign * 0.55f;
                    targetSpeed = Mathf.Min(targetSpeed, 5.0f);
                }
                else
                {
                    _encounterIsPlayer = isPlayer;
                    _encounterOtherAgent = otherAi;
                    TransitionTo(KinematicTrafficState.DetectOncoming);
                    return;
                }
            }

            float accel = targetSpeed < _currentSpeedMs ? brakingRate : accelerationRate;
            _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, targetSpeed, accel * dt);
            AdvanceAlongS(travelDirection * _currentSpeedMs * dt);
            StepLateral(targetLat, _currentSpeedMs, dt);
        }

        private void TickBrakeStop(float dt)
        {
            if (TryGetEncounterDeltaAndLat(out float deltaS, out float otherLat))
            {
                if (deltaS < -2.0f || IsLaterallyClear(otherLat, _lateralOffset))
                {
                    TransitionTo(KinematicTrafficState.Cruise);
                    return;
                }
            }

            _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, 0f, brakingRate * dt);
            AdvanceAlongS(travelDirection * _currentSpeedMs * dt);

            if (_currentSpeedMs <= 0.05f)
            {
                _currentSpeedMs = 0f;
                TransitionTo(KinematicTrafficState.Honk);
            }
        }

        private void TickHonk(float dt)
        {
            _currentSpeedMs = 0f;
            // Flash dippers at ~4 Hz
            bool lit = Mathf.FloorToInt(_stateTimer * 6f) % 2 == 0;
            SetDippers(lit);

            if (TryGetEncounterDeltaAndLat(out float deltaS, out float otherLat))
            {
                if (deltaS < -2.0f || IsLaterallyClear(otherLat, _lateralOffset))
                {
                    TransitionTo(KinematicTrafficState.Cruise);
                    return;
                }
            }

            if (_stateTimer >= honkDuration)
            {
                SetDippers(false);
                TransitionTo(KinematicTrafficState.Negotiate);
            }
        }

        #endregion

        #region R4: Negotiate, ReverseToBay, TuckIn, WaitForPass, ExitBay

        private void TickNegotiate()
        {
            if (TryGetEncounterDeltaAndLat(out float deltaS, out float otherLat))
            {
                if (deltaS < -2.0f || IsLaterallyClear(otherLat, _lateralOffset))
                {
                    TransitionTo(KinematicTrafficState.Cruise);
                    return;
                }
            }
            else
            {
                TransitionTo(KinematicTrafficState.Cruise);
                return;
            }

            // AI-vs-AI yield rule: larger class keeps right-of-way; tie -> uphill keeps right-of-way; tie -> instance ID
            if (!_encounterIsPlayer && _encounterOtherAgent != null)
            {
                bool otherYields = false;
                if (vehicleClass > _encounterOtherAgent.vehicleClass) otherYields = true;
                else if (vehicleClass == _encounterOtherAgent.vehicleClass)
                {
                    if (travelDirection > 0 && _encounterOtherAgent.travelDirection < 0) otherYields = true;
                    else if (travelDirection == _encounterOtherAgent.travelDirection && ActiveAgents.IndexOf(this) > ActiveAgents.IndexOf(_encounterOtherAgent)) otherYields = true;
                }

                if (otherYields)
                {
                    TransitionTo(KinematicTrafficState.WaitForPlayerToClear);
                    return;
                }
            }

            // Check if already inside a passing bay
            var currentBay = FindContainingBay(_s);
            if (currentBay != null && currentBay.maxVehicleClass >= vehicleClass)
            {
                _targetBay = currentBay;
                TransitionTo(KinematicTrafficState.TuckIn);
                return;
            }

            // Search for nearest passing bay behind this vehicle (in -travelDirection)
            _targetBay = roadData.FindNearestBay(_s, -travelDirection, 2f, maxBaySearchDistance, vehicleClass);
            if (_targetBay != null)
            {
                TransitionTo(KinematicTrafficState.ReverseToBay);
            }
            else
            {
                if (_encounterIsPlayer)
                {
                    OnTrafficAlert?.Invoke(this, "NARROW ROAD — PULL ASIDE OR REVERSE TO BAY");
                }
                TransitionTo(KinematicTrafficState.WaitForPlayerToClear);
            }
        }

        private void TickReverseToBay(float dt)
        {
            if (_targetBay == null)
            {
                TransitionTo(KinematicTrafficState.WaitForPlayerToClear);
                return;
            }

            // If oncoming passed or cleared while we reversed, resume
            if (TryGetEncounterDeltaAndLat(out float deltaS, out float otherLat))
            {
                if (deltaS < -3.0f || IsLaterallyClear(otherLat, _lateralOffset))
                {
                    TransitionTo(KinematicTrafficState.Cruise);
                    return;
                }
            }

            // Rear safety check so we don't reverse into another vehicle behind us
            if (IsBlockedBehind(9.0f))
            {
                _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, 0f, brakingRate * dt);
                if (_stateTimer > 6.0f)
                {
                    // Fallback: tuck where we are on hillside if stuck from behind
                    TransitionTo(KinematicTrafficState.TuckIn);
                }
                return;
            }

            float distToBay = (_s - _targetBay.sCenter) * travelDirection;
            float targetRevSpeed = Mathf.Lerp(reverseSpeedMs, 2.0f, Mathf.Clamp01(roadData.GetCurvatureAtS(_s) / 3.5f));
            _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, targetRevSpeed, accelerationRate * dt);
            AdvanceAlongS(-travelDirection * _currentSpeedMs * dt);

            if (distToBay <= 2.5f || _stateTimer >= 22.0f)
            {
                _currentSpeedMs = 0f;
                TransitionTo(KinematicTrafficState.TuckIn);
            }
        }

        private void TickTuckIn(float dt)
        {
            const float tuckTimeout = 4.5f;
            const float lateralTolerance = 0.10f;
            const float safeDistance = 9.0f;

            // Convert RoadData hillside sign (relative to uphill tangent) to agent's local right sign
            float targetLat = _targetBay != null
                ? _targetBay.side * travelDirection * _targetBay.pocketLateralOffset
                : travelDirection * 1.65f;

            float remaining = Mathf.Abs(targetLat - _lateralOffset);
            bool hasEncounter = TryGetEncounterDeltaAndLat(out float deltaS, out float otherLat);

            // Abort unnecessary manoeuvres without snapping back to the road centre.
            if (!_yieldingToPlayerHorn && (!hasEncounter || deltaS < -6.0f))
            {
                _currentSpeedMs = 0f;
                _yawOffsetDeg = Mathf.MoveTowards(_yawOffsetDeg, 0f, 60f * dt);
                _targetBay = null;
                TransitionTo(KinematicTrafficState.Cruise);
                return;
            }

            if (remaining <= lateralTolerance)
            {
                _currentSpeedMs = 0f;
                _yawOffsetDeg = Mathf.MoveTowards(_yawOffsetDeg, 0f, 60f * dt);
                TransitionTo(KinematicTrafficState.WaitForPass);
                return;
            }

            // Hard timeout: preserve the physical offset rather than teleporting.
            if (_stateTimer >= tuckTimeout)
            {
                _currentSpeedMs = 0f;
                _yawOffsetDeg = Mathf.MoveTowards(_yawOffsetDeg, 0f, 60f * dt);

                if (_yieldingToPlayerHorn ||
                    (hasEncounter && IsLaterallyClear(otherLat, _lateralOffset)))
                {
                    TransitionTo(KinematicTrafficState.WaitForPass);
                }
                else
                {
                    _targetBay = null;
                    TransitionTo(KinematicTrafficState.WaitForPlayerToClear);
                }
                return;
            }

            float dirSign = _yieldingToPlayerHorn ? 1f : -1f;

            // Never reverse into following traffic or creep into an obstruction.
            bool blocked = dirSign < 0f
                ? IsBlockedBehind(safeDistance)
                : (FindNearestSameDirectionAhead(out float sameDeltaS, out _) &&
                   sameDeltaS < safeDistance) ||
                  (FindNearestOncoming(out _, out _, out float aheadDeltaS, out float aheadLat) &&
                   aheadDeltaS < safeDistance &&
                   !IsLaterallyClear(aheadLat, _lateralOffset));

            if (blocked)
            {
                _currentSpeedMs = 0f;
                _yawOffsetDeg = Mathf.MoveTowards(_yawOffsetDeg, 0f, 60f * dt);
                return;
            }

            _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, 1.8f, accelerationRate * dt);
            AdvanceAlongS(dirSign * travelDirection * _currentSpeedMs * dt);
            StepLateral(targetLat, _currentSpeedMs, dt, dirSign);
        }

        private void TickWaitForPass()
        {
            _currentSpeedMs = 0f;
            _yawOffsetDeg = 0f;

            bool cleared = _stateTimer >= maxWaitTimeout;
            if (_yieldingToPlayerHorn)
            {
                cleared = !_hasPlayerState
                    || (travelDirection > 0 ? (_playerS - _s) > 6.0f : (_s - _playerS) > 6.0f)
                    || _stateTimer >= 8.0f;
            }
            else if (!cleared)
            {
                if (TryGetEncounterDeltaAndLat(out float deltaS, out _))
                {
                    if (deltaS < -6.0f) cleared = true;
                }
                else if (_stateTimer >= 2.0f)
                {
                    cleared = true;
                }
            }

            if (cleared)
            {
                _yieldingToPlayerHorn = false;
                TransitionTo(KinematicTrafficState.ExitBay);
            }
        }

        private void TickExitBay(float dt)
        {
            // Wait if another oncoming vehicle is right next to us
            float targetSpeed = cruiseSpeedMs * 0.65f;
            _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, targetSpeed, accelerationRate * dt);
            AdvanceAlongS(travelDirection * _currentSpeedMs * dt);
            StepLateral(0f, _currentSpeedMs, dt, 1f);

            if (Mathf.Abs(_lateralOffset) <= 0.10f || _stateTimer >= 5.0f)
            {
                _lateralOffset = 0f;
                _yawOffsetDeg = 0f;
                _targetBay = null;
                TransitionTo(KinematicTrafficState.Cruise);
            }
        }

        private void TickWaitForPlayerToClear()
        {
            const float passedDistance = 6.0f;
            const float lostEncounterGrace = 2.0f;

            _currentSpeedMs = 0f;
            _yawOffsetDeg = 0f;

            float timeout = Mathf.Max(2.0f, maxWaitTimeout);
            bool hasEncounter = TryGetEncounterDeltaAndLat(out float deltaS, out float otherLat);

            if (hasEncounter)
            {
                if (deltaS < -passedDistance ||
                    (deltaS >= 0f && IsLaterallyClear(otherLat, _lateralOffset)))
                {
                    _yieldingToPlayerHorn = false;
                    _targetBay = null;
                    TransitionTo(KinematicTrafficState.Cruise);
                    return;
                }
            }
            else if (_stateTimer >= lostEncounterGrace)
            {
                // Reacquire nearby threats before releasing a stale encounter.
                if (!FindNearestOncoming(out bool isPlayer, out KinematicTrafficAgent otherAi,
                                         out _, out float newLat) ||
                    IsLaterallyClear(newLat, _lateralOffset))
                {
                    _yieldingToPlayerHorn = false;
                    _targetBay = null;
                    TransitionTo(KinematicTrafficState.Cruise);
                    return;
                }

                _encounterIsPlayer = isPlayer;
                _encounterOtherAgent = otherAi;
            }

            if (_stateTimer < timeout)
                return;

            // Timeout triggers recovery, never permission to drive through a vehicle.
            _yieldingToPlayerHorn = false;
            _targetBay = null;
            TransitionTo(KinematicTrafficState.Cruise);
        }

        #endregion

        #region Spline-s Queries & Helpers

        private bool FindNearestSameDirectionAhead(out float bestDeltaS, out float aheadSpeed)
        {
            bestDeltaS = float.MaxValue;
            aheadSpeed = cruiseSpeedMs;
            bool found = false;

            for (int i = 0; i < ActiveAgents.Count; i++)
            {
                var other = ActiveAgents[i];
                if (other == null || other == this || other.travelDirection != travelDirection) continue;
                float delta = (other._s - _s) * travelDirection;
                if (delta > 0f && delta < followDistance && delta < bestDeltaS)
                {
                    bestDeltaS = delta;
                    aheadSpeed = other._currentSpeedMs;
                    found = true;
                }
            }
            return found;
        }

        private bool FindNearestOncoming(out bool isPlayer, out KinematicTrafficAgent otherAi, out float bestDeltaS, out float otherLat)
        {
            isPlayer = false;
            otherAi = null;
            bestDeltaS = float.MaxValue;
            otherLat = 0f;

            if (_hasPlayerState)
            {
                float deltaPlayer = (_playerS - _s) * travelDirection;
                if (deltaPlayer > 0f && deltaPlayer <= detectDistance)
                {
                    // Convert player lateral offset (relative to uphill tangent) to this agent's lateral space
                    float playerLatInAgentSpace = _playerLat * travelDirection;
                    isPlayer = true;
                    bestDeltaS = deltaPlayer;
                    otherLat = playerLatInAgentSpace;
                }
            }

            for (int i = 0; i < ActiveAgents.Count; i++)
            {
                var other = ActiveAgents[i];
                if (other == null || other == this || other.travelDirection == travelDirection) continue;
                if (other.CurrentState == KinematicTrafficState.WaitForPass) continue;

                float delta = (other._s - _s) * travelDirection;
                if (delta > 0f && delta <= detectDistance && delta < bestDeltaS)
                {
                    isPlayer = false;
                    otherAi = other;
                    bestDeltaS = delta;
                    otherLat = other._lateralOffset * -1f; // Opposite direction -> opposite local right
                }
            }

            return isPlayer || otherAi != null;
        }

        private bool TryGetEncounterDeltaAndLat(out float deltaS, out float otherLat)
        {
            deltaS = 0f;
            otherLat = 0f;

            if (_encounterIsPlayer && _hasPlayerState)
            {
                deltaS = (_playerS - _s) * travelDirection;
                otherLat = _playerLat * travelDirection;
                return Mathf.Abs(deltaS) < detectDistance * 2.2f;
            }

            if (_encounterOtherAgent != null && _encounterOtherAgent.gameObject.activeInHierarchy)
            {
                deltaS = (_encounterOtherAgent._s - _s) * travelDirection;
                otherLat = -_encounterOtherAgent._lateralOffset;
                return Mathf.Abs(deltaS) < detectDistance * 2.2f;
            }

            return false;
        }

        private bool IsBlockedBehind(float checkDist)
        {
            if (_hasPlayerState)
            {
                float d = (_s - _playerS) * travelDirection;
                if (d > 0f && d < checkDist && !IsLaterallyClear(_playerLat * travelDirection, _lateralOffset))
                    return true;
            }

            for (int i = 0; i < ActiveAgents.Count; i++)
            {
                var other = ActiveAgents[i];
                if (other == null || other == this) continue;
                float d = (_s - other._s) * travelDirection;
                if (d > 0f && d < checkDist) return true;
            }
            return false;
        }

        private bool IsLaterallyClear(float otherLatInAgentSpace, float myLat)
        {
            return Mathf.Abs(otherLatInAgentSpace - myLat) >= passClearanceLateral;
        }

        private RoadPassingBay FindContainingBay(float s)
        {
            var bays = roadData.PassingBays;
            if (bays == null) return null;
            for (int i = 0; i < bays.Count; i++)
            {
                if (s >= bays[i].sStart && s <= bays[i].sEnd)
                    return bays[i];
            }
            return null;
        }

        private void AdvanceAlongS(float deltaS)
        {
            _s += deltaS;
            if (loopAtRouteEnds)
            {
                if (_s >= roadData.TotalLength - 5f) _s = 10f;
                else if (_s <= 5f) _s = roadData.TotalLength - 10f;
            }
            else
            {
                _s = Mathf.Clamp(_s, 0f, roadData.TotalLength);
            }
        }

        private void StepLateral(float targetLat, float speedMs, float dt, float travelSign = 1f)
        {
            float absSpeed = Mathf.Abs(speedMs);
            if (absSpeed < 0.1f)
            {
                _yawOffsetDeg = Mathf.MoveTowards(_yawOffsetDeg, 0f, 45f * dt);
                return;
            }

            float maxLatStep = Mathf.Min(2.4f, absSpeed * 0.65f) * dt;
            float prev = _lateralOffset;
            _lateralOffset = Mathf.MoveTowards(_lateralOffset, targetLat, maxLatStep);

            float delta = _lateralOffset - prev;
            float desiredYaw = Mathf.Abs(delta) > 0.001f ? Mathf.Clamp(Mathf.Sign(delta) * travelSign * 14f, -18f, 18f) : 0f;
            _yawOffsetDeg = Mathf.MoveTowards(_yawOffsetDeg, desiredYaw, 70f * dt);
        }

        private void SetDippers(bool lit)
        {
            if (_dippersLit == lit || headlightDippers == null) return;
            _dippersLit = lit;
            if (_dipperPropBlock == null) _dipperPropBlock = new MaterialPropertyBlock();

            Color col = lit ? new Color(2.4f, 2.1f, 1.0f, 1f) : new Color(0.15f, 0.14f, 0.1f, 1f);
            for (int i = 0; i < headlightDippers.Length; i++)
            {
                if (headlightDippers[i] == null) continue;
                headlightDippers[i].GetPropertyBlock(_dipperPropBlock);
                _dipperPropBlock.SetColor(EmissionColorId, col);
                headlightDippers[i].SetPropertyBlock(_dipperPropBlock);
            }
        }

        #endregion

        #region Pose & Visuals (R2)

        protected void ComputePoseAtS(float s, float latOffset, out Vector3 worldPos, out Quaternion worldRot, out float curvature)
        {
            roadData.EvaluateAtS(s, out Vector3 splinePos, out Vector3 tan, out curvature, out _);

            Vector3 fwd = travelDirection >= 0 ? tan : -tan;
            Vector3 flatFwd = new Vector3(fwd.x, 0f, fwd.z);
            if (flatFwd.sqrMagnitude < 0.0001f) flatFwd = Vector3.forward;
            flatFwd.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;
            worldPos = splinePos + right * latOffset;

            if (TrySampleRoadSurfaceY(worldPos, out float roadY, out Vector3 roadNormal))
            {
                worldPos.y = roadY;
                Vector3 up = Vector3.Dot(roadNormal, Vector3.up) > 0.7f
                    ? Vector3.Slerp(Vector3.up, roadNormal, 0.85f)
                    : Vector3.up;
                Vector3 projFwd = Vector3.ProjectOnPlane(fwd, up).normalized;
                if (projFwd.sqrMagnitude < 0.0001f) projFwd = flatFwd;
                worldRot = Quaternion.LookRotation(projFwd, up);
            }
            else
            {
                worldRot = Quaternion.LookRotation(fwd, Vector3.up);
            }

            if (Mathf.Abs(_yawOffsetDeg) > 0.05f)
            {
                worldRot *= Quaternion.Euler(0f, _yawOffsetDeg, 0f);
            }
        }

        private static readonly RaycastHit[] _groundHits = new RaycastHit[8];

        private bool TrySampleRoadSurfaceY(Vector3 pos, out float y, out Vector3 normal)
        {
            y = pos.y;
            normal = Vector3.up;
            int groundMask = ~((1 << 8) | (1 << 9) | (1 << 14) | (1 << 15) | (1 << 16));
            int count = Physics.RaycastNonAlloc(pos + Vector3.up * 2.5f, Vector3.down, _groundHits, 6.0f, groundMask, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                var h = _groundHits[i];
                if (h.collider == null) continue;
                if (h.collider.transform == transform || h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<KinematicTrafficAgent>() != null) continue;
                if (h.collider.GetComponentInParent<HillDrive.Vehicle.CarController>() != null) continue;

                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    y = h.point.y;
                    normal = h.normal;
                    found = true;
                }
            }
            return found;
        }

        private void UpdateVisualSuspensionAndWheels(float dt, float curvature)
        {
            if (wheelVisuals != null && Mathf.Abs(_currentSpeedMs) > 0.05f)
            {
                float deg = (_currentSpeedMs / Mathf.Max(0.15f, wheelRadius)) * Mathf.Rad2Deg * dt;
                for (int i = 0; i < wheelVisuals.Length; i++)
                {
                    if (wheelVisuals[i] != null)
                        wheelVisuals[i].Rotate(Vector3.right, deg, Space.Self);
                }
            }

            if (visualRoot != null && _visualBaseCaptured)
            {
                float targetRoll = Mathf.Clamp(curvature * _currentSpeedMs * 0.14f, -maxRollDegrees, maxRollDegrees);
                float targetPitch = Mathf.Clamp(-(_currentSpeedMs / Mathf.Max(1f, cruiseSpeedMs)) * 0.8f, -maxPitchDegrees, maxPitchDegrees);
                float microBounce = Mathf.Sin(_s * 1.35f) * 0.012f * Mathf.Clamp01(Mathf.Abs(_currentSpeedMs) / 3f);

                _visualRoll = Mathf.Lerp(_visualRoll, targetRoll, dt * suspensionSmooth);
                _visualPitch = Mathf.Lerp(_visualPitch, targetPitch, dt * suspensionSmooth);

                visualRoot.localPosition = _visualBaseLocalPos + new Vector3(0f, microBounce, 0f);
                visualRoot.localRotation = _visualBaseLocalRot * Quaternion.Euler(_visualPitch, 0f, _visualRoll);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            UnityEditor.Handles.Label(transform.position + Vector3.up * 2.4f,
                $"AI [{CurrentState}] s={_s:F0}m dir={travelDirection} v={_currentSpeedMs * 3.6f:F0}km/h");
        }
#endif
        #endregion
    }
}
