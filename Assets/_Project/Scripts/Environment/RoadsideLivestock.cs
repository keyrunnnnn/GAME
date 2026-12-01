using System;
using System.Collections;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.Environment
{
    public enum LivestockType
    {
        PahadiCow,
        MountainGoat
    }

    public enum LivestockState
    {
        IdleOnRoad,
        Alert,
        TrottingToShoulder,
        GrazingOnShoulder
    }

    /// <summary>
    /// Phase 7: Mountain Roadside Livestock Obstacle (Pahadi Cow / Mountain Goat).
    /// Idles or grazes on the narrow single-lane road, forcing the player to slow down.
    /// When the player honks the horn or approaches and waits, it bleats/moos,
    /// turns toward the roadside shoulder, and trots out of the vehicle's path.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RoadsideLivestock : MonoBehaviour
    {
        [Header("Livestock Profile")]
        [SerializeField] private LivestockType livestockType = LivestockType.PahadiCow;
        [SerializeField] private LivestockState currentState = LivestockState.IdleOnRoad;

        [Header("Detection & Reaction")]
        [Tooltip("Distance (meters) at which approaching player car puts livestock on alert.")]
        [SerializeField] private float approachDetectRadius = 22f;

        [Tooltip("Max distance (meters) at which player horn triggers an immediate startle & trot.")]
        [SerializeField] private float hornDetectRadius = 45f;

        [Tooltip("Delay (seconds) before livestock moves if player simply stops in front without honking.")]
        [SerializeField] private float patienceWaitDelay = 3.2f;

        [Header("Movement & Escape Path")]
        [Tooltip("Speed when trotting off the roadway to the shoulder (m/s).")]
        [SerializeField] private float trotSpeed = 2.6f;

        [Tooltip("Rotation turn speed when turning toward escape path (deg/s).")]
        [SerializeField] private float turnSpeed = 160f;

        [Tooltip("World direction or lateral offset vector toward safe hillside shoulder.")]
        [SerializeField] private Vector3 escapeOffset = new Vector3(3.6f, 0f, 1.2f);

        [Header("Audio SFX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip mooBleatClip;
        [Range(0.2f, 1.0f)]
        [SerializeField] private float mooVolume = 0.85f;

        [Header("Procedural Animation Nodes")]
        [SerializeField] private Transform headTransform;
        [SerializeField] private Transform bodyTransform;
        [SerializeField] private Transform[] legTransforms;

        // Public accessors
        public LivestockType Type => livestockType;
        public LivestockState CurrentState => currentState;
        public bool IsClearedFromRoad => currentState == LivestockState.GrazingOnShoulder;

        private Transform _playerTransform;
        private Vector3 _startPosition;
        private Vector3 _targetShoulderPosition;
        private float _approachTimer;
        private float _animTime;
        private bool _hasReactedToHorn;

        private void Awake()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                    audioSource.spatialBlend = 1.0f;
                    audioSource.minDistance = 3f;
                    audioSource.maxDistance = 60f;
                    audioSource.playOnAwake = false;
                }
            }

            _startPosition = transform.position;
            // Target safe shoulder position offset laterally
            _targetShoulderPosition = _startPosition + transform.TransformDirection(escapeOffset);
        }

        private void OnEnable()
        {
            CarEffectsController.OnPlayerHornHonked += HandlePlayerHorn;
        }

        private void OnDisable()
        {
            CarEffectsController.OnPlayerHornHonked -= HandlePlayerHorn;
        }

        private void Start()
        {
            FindPlayerCar();
        }

        private void Update()
        {
            if (_playerTransform == null)
            {
                FindPlayerCar();
                if (_playerTransform == null) return;
            }

            float distToPlayer = Vector3.Distance(transform.position, _playerTransform.position);

            switch (currentState)
            {
                case LivestockState.IdleOnRoad:
                    UpdateIdle(distToPlayer);
                    break;

                case LivestockState.Alert:
                    UpdateAlert(distToPlayer);
                    break;

                case LivestockState.TrottingToShoulder:
                    UpdateTrotting();
                    break;

                case LivestockState.GrazingOnShoulder:
                    UpdateGrazing();
                    break;
            }
        }

        private void FindPlayerCar()
        {
            var car = FindAnyObjectByType<CarController>();
            if (car != null)
                _playerTransform = car.transform;
            else
            {
                var cam = Camera.main;
                if (cam != null) _playerTransform = cam.transform;
            }
        }

        private void UpdateIdle(float distToPlayer)
        {
            // Subtle head twitch / idle bob
            _animTime += Time.deltaTime * 1.5f;
            if (headTransform != null)
            {
                headTransform.localRotation = Quaternion.Euler(Mathf.Sin(_animTime * 1.2f) * 6f, Mathf.Cos(_animTime * 0.8f) * 8f, 0f);
            }

            if (distToPlayer <= approachDetectRadius)
            {
                currentState = LivestockState.Alert;
                _approachTimer = 0f;
                PlaySound();
            }
        }

        private void UpdateAlert(float distToPlayer)
        {
            _animTime += Time.deltaTime * 3.0f;

            // Turn head toward approaching car
            if (headTransform != null && _playerTransform != null)
            {
                Vector3 toPlayer = (_playerTransform.position - headTransform.position).normalized;
                Quaternion lookRot = Quaternion.LookRotation(transform.InverseTransformDirection(toPlayer));
                headTransform.localRotation = Quaternion.Slerp(headTransform.localRotation, lookRot, Time.deltaTime * 6f);
            }

            _approachTimer += Time.deltaTime;
            // If player gets very close (< 9m) or has waited out patience delay, start trotting
            if (distToPlayer < 9.5f || _approachTimer >= patienceWaitDelay)
            {
                StartTrotting();
            }
        }

        private void UpdateTrotting()
        {
            Vector3 toTarget = _targetShoulderPosition - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist < 0.45f)
            {
                currentState = LivestockState.GrazingOnShoulder;
                // Reset legs to rest
                ResetLegs();
                return;
            }

            // Rotate toward escape shoulder
            Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);

            // Move forward
            transform.position += transform.forward * (trotSpeed * Time.deltaTime);

            // Procedural trotting leg swing & body bob (super light on CPU)
            _animTime += Time.deltaTime * (trotSpeed * 3.8f);
            float legSwing = Mathf.Sin(_animTime * 6f) * 22f;

            if (legTransforms != null && legTransforms.Length >= 4)
            {
                // Alternating diagonal trot
                if (legTransforms[0] != null) legTransforms[0].localRotation = Quaternion.Euler(legSwing, 0f, 0f);
                if (legTransforms[1] != null) legTransforms[1].localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
                if (legTransforms[2] != null) legTransforms[2].localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
                if (legTransforms[3] != null) legTransforms[3].localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            }

            if (bodyTransform != null)
            {
                float bob = Mathf.Abs(Mathf.Sin(_animTime * 6f)) * 0.06f;
                bodyTransform.localPosition = new Vector3(0f, bob, 0f);
            }
        }

        private void UpdateGrazing()
        {
            _animTime += Time.deltaTime * 0.8f;
            // Peaceful head lowered grazing on roadside grass
            if (headTransform != null)
            {
                headTransform.localRotation = Quaternion.Euler(24f + Mathf.Sin(_animTime * 2f) * 5f, Mathf.Cos(_animTime * 1.5f) * 6f, 0f);
            }
        }

        private void StartTrotting()
        {
            if (currentState == LivestockState.TrottingToShoulder || currentState == LivestockState.GrazingOnShoulder)
                return;

            currentState = LivestockState.TrottingToShoulder;
            PlaySound();
        }

        private void HandlePlayerHorn()
        {
            if (currentState == LivestockState.GrazingOnShoulder) return;

            if (_playerTransform != null)
            {
                float dist = Vector3.Distance(transform.position, _playerTransform.position);
                if (dist <= hornDetectRadius)
                {
                    _hasReactedToHorn = true;
                    StartTrotting();
                }
            }
            else
            {
                StartTrotting();
            }
        }

        public void PlaySound()
        {
            if (audioSource != null && mooBleatClip != null && !audioSource.isPlaying)
            {
                audioSource.clip = mooBleatClip;
                audioSource.volume = mooVolume;
                audioSource.pitch = livestockType == LivestockType.MountainGoat ? UnityEngine.Random.Range(1.15f, 1.35f) : UnityEngine.Random.Range(0.88f, 1.05f);
                audioSource.Play();
            }
        }

        private void ResetLegs()
        {
            if (legTransforms != null)
            {
                foreach (var leg in legTransforms)
                {
                    if (leg != null) leg.localRotation = Quaternion.identity;
                }
            }
            if (bodyTransform != null)
                bodyTransform.localPosition = Vector3.zero;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, approachDetectRadius);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, hornDetectRadius);

            Gizmos.color = Color.green;
            Vector3 target = Application.isPlaying ? _targetShoulderPosition : (transform.position + transform.TransformDirection(escapeOffset));
            Gizmos.DrawLine(transform.position, target);
            Gizmos.DrawWireSphere(target, 0.5f);
        }
    }
}
