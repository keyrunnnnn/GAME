using HillDrive.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HillDrive.UI
{
    /// <summary>
    /// Multi-touch-safe on-screen steering wheel supporting continuous multi-turn rotation
    /// (default 360 deg each side; selectable 270/360/450/540), 2 deg center deadzone,
    /// and speed-scaled deg/s return-to-center.
    /// </summary>
    public class TouchSteeringWheel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        [SerializeField] private RectTransform wheelGraphic;
        [SerializeField] private float maxWheelAngle = 360f;
        [SerializeField] private float deadzoneDegrees = 2.0f;
        [SerializeField] private float baseReturnDegPerSec = 420f;
        [SerializeField] private float dragSensitivity = 1.15f;
        [SerializeField, Range(1f, 2.0f)] private float responseExponent = 1.20f;

        private float _sensitivityMultiplier = 1f;
        private float _vehicleSpeedKmh;

        public float MaxWheelAngle => maxWheelAngle;
        public float CurrentAngleDegrees => _currentAngle;
        public bool IsHeld => _activePointerId != int.MinValue;

        private int _activePointerId = int.MinValue;
        private float _currentAngle;
        private float _lastPointerAngle;

        private void Awake()
        {
            maxWheelAngle = Mathf.Clamp(GameSettings.WheelMaxAngle, 270f, 540f);
            ApplySizeScale(GameSettings.SteeringSize);
        }

        private void OnDisable()
        {
            _activePointerId = int.MinValue;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) _activePointerId = int.MinValue;
        }

        public void SetSensitivityMultiplier(float mult)
        {
            _sensitivityMultiplier = Mathf.Clamp(mult, 0.4f, 2.0f);
        }

        public void ApplySizeScale(float scale)
        {
            float s = Mathf.Clamp(scale, 0.8f, 1.2f);
            transform.localScale = Vector3.one * s;
        }

        public void SetVehicleSpeedKmh(float speedKmh)
        {
            _vehicleSpeedKmh = Mathf.Max(0f, speedKmh);
        }

        public void SetMaxWheelAngle(float angleDeg)
        {
            maxWheelAngle = Mathf.Clamp(angleDeg, 270f, 540f);
            _currentAngle = Mathf.Clamp(_currentAngle, -maxWheelAngle, maxWheelAngle);
            GameSettings.WheelMaxAngle = maxWheelAngle;
            ApplyVisualRotation();
        }

        /// <summary>Normalized steering value in [-1, 1] with 2 deg deadzone and gentle curve.</summary>
        public float SteerValue
        {
            get
            {
                float absAngle = Mathf.Abs(_currentAngle);
                if (absAngle <= deadzoneDegrees) return 0f;
                float span = Mathf.Max(1f, maxWheelAngle - deadzoneDegrees);
                float linear = Mathf.Clamp01((absAngle - deadzoneDegrees) / span);
                return Mathf.Sign(_currentAngle) * Mathf.Pow(linear, responseExponent);
            }
        }

        private void Update()
        {
            if (!IsHeld && Mathf.Abs(_currentAngle) > 0.01f)
            {
                float speedBoost = Mathf.Lerp(1.0f, 1.5f, Mathf.Clamp01(_vehicleSpeedKmh / 60f));
                float rate = baseReturnDegPerSec * speedBoost;
                _currentAngle = Mathf.MoveTowards(_currentAngle, 0f, rate * Time.unscaledDeltaTime);
                ApplyVisualRotation();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != int.MinValue) return;
            _activePointerId = eventData.pointerId;
            _lastPointerAngle = GetPointerAngle(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;

            float newAngle = GetPointerAngle(eventData);
            float delta = Mathf.DeltaAngle(_lastPointerAngle, newAngle);
            _lastPointerAngle = newAngle;

            // Unity UI Z rotation is counter-clockwise positive, so negate for clockwise-right steer
            _currentAngle = Mathf.Clamp(_currentAngle - delta * dragSensitivity * _sensitivityMultiplier, -maxWheelAngle, maxWheelAngle);
            ApplyVisualRotation();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            _activePointerId = int.MinValue;
        }

        public void OnCancel(BaseEventData eventData)
        {
            _activePointerId = int.MinValue;
        }

        public void SetExternalVisualAngle(float normalizedSteer)
        {
            if (IsHeld) return;
            _currentAngle = Mathf.Clamp(normalizedSteer, -1f, 1f) * maxWheelAngle;
            ApplyVisualRotation();
        }

        private float GetPointerAngle(PointerEventData eventData)
        {
            RectTransform rt = wheelGraphic != null ? wheelGraphic : (RectTransform)transform;
            Vector2 screenCenter = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, rt.position);
            Vector2 dir = eventData.position - screenCenter;
            return Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        }

        private void ApplyVisualRotation()
        {
            if (wheelGraphic != null)
            {
                wheelGraphic.localEulerAngles = new Vector3(0f, 0f, -_currentAngle);
            }
        }
    }
}
