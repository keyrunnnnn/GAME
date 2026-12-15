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
        [SerializeField] private FixedAnchorCameraRig fpvCamera;
        [SerializeField] private float dragSensitivityX = 0.26f;
        [SerializeField] private float dragSensitivityY = 0.20f;

        private int _activePointerId = int.MinValue;
        private Vector2 _lastPointerPos;

        public bool IsDragging => _activePointerId != int.MinValue;

        public void BindCamera(ChaseCameraController cam)
        {
            chaseCamera = cam;
            if (fpvCamera == null) fpvCamera = FindAnyObjectByType<FixedAnchorCameraRig>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != int.MinValue) return;
            _activePointerId = eventData.pointerId;
            _lastPointerPos = eventData.position;
            if (chaseCamera != null) chaseCamera.OnOrbitDragStart();
            if (fpvCamera == null) fpvCamera = FindAnyObjectByType<FixedAnchorCameraRig>();
            if (fpvCamera != null) fpvCamera.OnLookDragStart();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;

            Vector2 delta = eventData.position - _lastPointerPos;
            _lastPointerPos = eventData.position;

            float deltaYaw = delta.x * dragSensitivityX;
            float deltaPitch = -delta.y * dragSensitivityY;
            if (chaseCamera != null) chaseCamera.AddOrbitDelta(deltaYaw, deltaPitch);
            if (fpvCamera != null) fpvCamera.AddLookDelta(deltaYaw, deltaPitch);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            _activePointerId = int.MinValue;
            if (chaseCamera != null) chaseCamera.OnOrbitDragEnd();
            if (fpvCamera != null) fpvCamera.OnLookDragEnd();
        }

        private void OnDisable()
        {
            if (_activePointerId != int.MinValue)
            {
                _activePointerId = int.MinValue;
                if (chaseCamera != null) chaseCamera.OnOrbitDragEnd();
                if (fpvCamera != null) fpvCamera.OnLookDragEnd();
            }
        }
    }
}
