using UnityEngine;
using UnityEngine.EventSystems;

namespace HillDrive.CameraSystem
{
    /// <summary>
    /// Multi-touch-safe transparent touch zone spanning the screen (behind HUD buttons)
    /// allowing mobile players to swipe/drag their finger to freely rotate and orbit
    /// the chase camera around the vehicle.
    /// </summary>
    public class TouchOrbitZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private ChaseCameraController chaseCamera;
        [SerializeField] private float dragSensitivityX = 0.26f;
        [SerializeField] private float dragSensitivityY = 0.20f;

        private int _activePointerId = int.MinValue;
        private Vector2 _lastPointerPos;

        public bool IsDragging => _activePointerId != int.MinValue;

        public void BindCamera(ChaseCameraController cam)
        {
            chaseCamera = cam;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != int.MinValue) return;
            _activePointerId = eventData.pointerId;
            _lastPointerPos = eventData.position;
            if (chaseCamera != null) chaseCamera.OnOrbitDragStart();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;

            Vector2 delta = eventData.position - _lastPointerPos;
            _lastPointerPos = eventData.position;

            if (chaseCamera != null)
            {
                float deltaYaw = delta.x * dragSensitivityX;
                float deltaPitch = -delta.y * dragSensitivityY;
                chaseCamera.AddOrbitDelta(deltaYaw, deltaPitch);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            _activePointerId = int.MinValue;
            if (chaseCamera != null) chaseCamera.OnOrbitDragEnd();
        }

        private void OnDisable()
        {
            if (_activePointerId != int.MinValue)
            {
                _activePointerId = int.MinValue;
                if (chaseCamera != null) chaseCamera.OnOrbitDragEnd();
            }
        }
    }
}
