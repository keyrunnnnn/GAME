using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HillDrive.UI
{
    /// <summary>
    /// Handles interactive 3D vehicle turntable rotation on the Home Screen:
    /// - Continuous smooth right-to-left auto-rotation when idle.
    /// - Touch/click & hold on the 3D vehicle pauses auto-rotation.
    /// - Horizontal drag manually rotates the vehicle smoothly in the drag direction.
    /// - Releasing touch smoothly resumes auto-rotation without sudden jumps.
    /// </summary>
    public class InteractiveTurntable : MonoBehaviour
    {
        [SerializeField] private float autoRotateSpeed = -16f; // Negative = right to left
        [SerializeField] private float dragSensitivity = 0.35f;
        [SerializeField] private Camera raycastCamera;

        private bool _isHoldingVehicle;
        private float _lastPointerX;
        private float _currentAutoSpeed;

        private void Awake()
        {
            _currentAutoSpeed = autoRotateSpeed;
            if (raycastCamera == null) raycastCamera = Camera.main;
        }

        private void Update()
        {
            HandlePointerInput();

            if (!_isHoldingVehicle)
            {
                _currentAutoSpeed = Mathf.Lerp(_currentAutoSpeed, autoRotateSpeed, Time.unscaledDeltaTime * 5f);
                transform.Rotate(Vector3.up, _currentAutoSpeed * Time.unscaledDeltaTime, Space.World);
            }
        }

        private void HandlePointerInput()
        {
            bool pressedThisFrame = false;
            bool isHeld = false;
            bool releasedThisFrame = false;
            Vector2 pointerPos = Vector2.zero;
            int pointerId = -1;

#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                var touch = Touchscreen.current.primaryTouch;
                pointerPos = touch.position.ReadValue();
                pointerId = touch.touchId.ReadValue();
                pressedThisFrame = touch.press.wasPressedThisFrame;
                isHeld = true;
            }
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
            {
                releasedThisFrame = true;
            }
            else if (Mouse.current != null)
            {
                pointerPos = Mouse.current.position.ReadValue();
                pressedThisFrame = Mouse.current.leftButton.wasPressedThisFrame;
                isHeld = Mouse.current.leftButton.isPressed;
                releasedThisFrame = Mouse.current.leftButton.wasReleasedThisFrame;
            }
#else
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                pointerPos = t.position;
                pointerId = t.fingerId;
                pressedThisFrame = t.phase == TouchPhase.Began;
                isHeld = t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary;
                releasedThisFrame = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            }
            else
            {
                pointerPos = Input.mousePosition;
                pressedThisFrame = Input.GetMouseButtonDown(0);
                isHeld = Input.GetMouseButton(0);
                releasedThisFrame = Input.GetMouseButtonUp(0);
            }
#endif

            if (pressedThisFrame)
            {
                if (!IsPointerOverUi(pointerId) && IsPointerOnTurntableVehicle(pointerPos))
                {
                    _isHoldingVehicle = true;
                    _lastPointerX = pointerPos.x;
                    _currentAutoSpeed = 0f;
                }
            }
            else if (_isHoldingVehicle && isHeld)
            {
                float deltaX = pointerPos.x - _lastPointerX;
                _lastPointerX = pointerPos.x;
                if (Mathf.Abs(deltaX) > 0.01f)
                {
                    transform.Rotate(Vector3.up, -deltaX * dragSensitivity, Space.World);
                }
            }
            else if (releasedThisFrame || !isHeld)
            {
                _isHoldingVehicle = false;
            }
        }

        private bool IsPointerOverUi(int pointerId)
        {
            if (EventSystem.current == null) return false;
            if (pointerId >= 0 && EventSystem.current.IsPointerOverGameObject(pointerId)) return true;
            return EventSystem.current.IsPointerOverGameObject();
        }

        private bool IsPointerOnTurntableVehicle(Vector2 screenPos)
        {
            if (raycastCamera == null) raycastCamera = Camera.main;
            if (raycastCamera == null) return false;

            Ray ray = raycastCamera.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f))
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                    return true;
            }

            // Fallback: check renderer bounds if showcase prefab has no colliders
            foreach (var r in GetComponentsInChildren<Renderer>(false))
            {
                if (r.bounds.IntersectRay(ray))
                    return true;
            }
            return false;
        }
    }
}
