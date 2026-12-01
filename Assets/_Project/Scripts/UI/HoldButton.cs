using UnityEngine;
using UnityEngine.EventSystems;

namespace HillDrive.UI
{
    /// <summary>
    /// Multi-touch-safe hold button for mobile Accelerator / Brake pedals.
    /// Hold to press, release (or exit pointer) to release.
    /// </summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ICancelHandler
    {
        [SerializeField] private float pressedScale = 0.94f;

        public bool IsPressed => _activePointerId != int.MinValue;

        private int _activePointerId = int.MinValue;
        private Vector3 _initialScale = Vector3.one;

        private void Awake()
        {
            _initialScale = transform.localScale;
        }

        private void OnDisable()
        {
            Release();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) Release();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != int.MinValue) return;
            _activePointerId = eventData.pointerId;
            transform.localScale = _initialScale * pressedScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            Release();
        }

        public void OnCancel(BaseEventData eventData)
        {
            Release();
        }

        private void Release()
        {
            _activePointerId = int.MinValue;
            transform.localScale = _initialScale;
        }
    }
}
