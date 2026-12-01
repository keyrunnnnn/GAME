using HillDrive.Vehicle;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace HillDrive.Gameplay
{
    /// <summary>
    /// Moves an oncoming mountain vehicle downhill along the road spline in the opposing lane,
    /// using forward SphereCast collision avoidance to brake smoothly, flash headlights, and honk when meeting the player.
    /// </summary>
    public class OncomingTrafficCar : MonoBehaviour
    {
        [SerializeField] private SplineContainer roadSpline;
        [SerializeField] private float cruiseSpeedMs = 8.5f;
        [SerializeField] private float laneLateralOffset = -2.15f;
        [SerializeField, Range(0f, 1f)] private float startProgress = 0.75f;
        [SerializeField] private AudioSource hornAudio;
        [SerializeField] private float hornTriggerDistance = 38f;
        [SerializeField] private float brakeCheckDistance = 26f;
        [SerializeField] private Transform[] wheelVisuals;
        [SerializeField] private Renderer[] headlightDippers;

        private float _distanceAlongSpline;
        private float _totalLength;
        private float _currentSpeedMs;
        private Transform _playerCar;
        private float _hornCooldown;
        private bool _lastDipperLit;
        private MaterialPropertyBlock _dipperPropBlock;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Start()
        {
            if (roadSpline == null) roadSpline = FindAnyObjectByType<SplineContainer>();
            var player = FindAnyObjectByType<CarController>();
            if (player != null) _playerCar = player.transform;

            _currentSpeedMs = cruiseSpeedMs;
            if (roadSpline != null && roadSpline.Spline != null)
            {
                _totalLength = Mathf.Max(1f, roadSpline.Spline.GetLength());
                _distanceAlongSpline = Mathf.Clamp01(startProgress) * _totalLength;
            }
        }

        public void BindPlayer(Transform playerTransform)
        {
            _playerCar = playerTransform;
        }

        public void Configure(SplineContainer spline, float normalizedStart, float speedMs, AudioSource horn)
        {
            roadSpline = spline;
            startProgress = normalizedStart;
            cruiseSpeedMs = speedMs;
            _currentSpeedMs = speedMs;
            hornAudio = horn;
            if (roadSpline != null && roadSpline.Spline != null)
            {
                _totalLength = Mathf.Max(1f, roadSpline.Spline.GetLength());
                _distanceAlongSpline = Mathf.Clamp01(startProgress) * _totalLength;
            }
        }

        private void Update()
        {
            if (roadSpline == null || roadSpline.Spline == null || _totalLength <= 1f) return;

            bool blockedAhead = CheckPlayerBlockingAhead(out float distToPlayer);
            float targetSpeed = blockedAhead ? 0f : cruiseSpeedMs;
            _currentSpeedMs = Mathf.MoveTowards(_currentSpeedMs, targetSpeed, Time.deltaTime * (blockedAhead ? 14f : 6f));

            _distanceAlongSpline -= _currentSpeedMs * Time.deltaTime;
            if (_distanceAlongSpline < 25f)
                _distanceAlongSpline = _totalLength - 25f;

            float t = Mathf.Clamp01(_distanceAlongSpline / _totalLength);
            Spline spline = roadSpline.Spline;

            Vector3 pos = roadSpline.transform.TransformPoint((Vector3)spline.EvaluatePosition(t));
            Vector3 uphillTan = roadSpline.transform.TransformDirection((Vector3)spline.EvaluateTangent(t)).normalized;
            Vector3 downhillFwd = -uphillTan;
            Vector3 flatDown = new Vector3(downhillFwd.x, 0f, downhillFwd.z).normalized;
            if (flatDown.sqrMagnitude < 0.001f) flatDown = Vector3.back;

            Vector3 leftOfDownhill = Vector3.Cross(flatDown, Vector3.up).normalized;
            Vector3 targetPos = pos + leftOfDownhill * laneLateralOffset + Vector3.up * 0.08f;
            Quaternion targetRot = Quaternion.LookRotation(downhillFwd, Vector3.up);

            transform.SetPositionAndRotation(targetPos, targetRot);

            if (wheelVisuals != null && _currentSpeedMs > 0.05f)
            {
                float wheelSpinDeg = (_currentSpeedMs / 0.36f) * Mathf.Rad2Deg * Time.deltaTime;
                foreach (var w in wheelVisuals)
                {
                    if (w != null) w.Rotate(Vector3.right, wheelSpinDeg, Space.Self);
                }
            }

            if (_hornCooldown > 0f) _hornCooldown -= Time.deltaTime;
            bool approaching = _playerCar != null && distToPlayer < hornTriggerDistance;
            if (approaching && hornAudio != null && hornAudio.clip != null && _hornCooldown <= 0f)
            {
                hornAudio.Play();
                _hornCooldown = 7.5f;
            }

            UpdateHeadlightDipper(blockedAhead);
        }

        private bool CheckPlayerBlockingAhead(out float playerDist)
        {
            playerDist = float.MaxValue;
            if (_playerCar == null) return false;
            playerDist = Vector3.Distance(transform.position, _playerCar.position);
            if (playerDist > brakeCheckDistance) return false;

            // Start cast ahead of our own bumper so we never hit our own collider
            Vector3 origin = transform.position + transform.forward * 2.65f + Vector3.up * 0.9f;
            float castRange = Mathf.Max(2f, brakeCheckDistance - 2.65f);
            if (Physics.SphereCast(origin, 1.15f, transform.forward, out RaycastHit hit, castRange, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.transform.GetComponentInParent<CarController>() != null;
            }
            return false;
        }

        private void UpdateHeadlightDipper(bool flash)
        {
            if (headlightDippers == null || headlightDippers.Length == 0) return;
            bool pulse = flash && (Mathf.FloorToInt(Time.time * 6f) % 2 == 0);
            if (pulse == _lastDipperLit) return;
            _lastDipperLit = pulse;

            if (_dipperPropBlock == null) _dipperPropBlock = new MaterialPropertyBlock();
            _dipperPropBlock.SetColor(EmissionColorId, pulse ? new Color(3f, 2.8f, 2.2f) : Color.black);
            foreach (var r in headlightDippers)
            {
                if (r != null)
                {
                    if (r.sharedMaterial != null) r.sharedMaterial.EnableKeyword("_EMISSION");
                    r.SetPropertyBlock(_dipperPropBlock);
                }
            }
        }
    }
}
