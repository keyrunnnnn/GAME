using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillDrive.Gameplay.Traffic
{
    /// <summary>
    /// World-space overhead billboard floating above AI traffic vehicles.
    /// Displays animated horn speech bubbles, reverse warnings, and yield status indicators.
    /// </summary>
    public class OverheadTrafficBillboard : MonoBehaviour
    {
        [SerializeField] private Canvas billboardCanvas;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Image statusBackground;
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 2.2f, 0f);

        private Transform _mainCameraTransform;
        private float _displayTimer;
        private bool _isPulsing;

        private static readonly Color ColorHorn = new Color(0.98f, 0.72f, 0.10f, 0.95f);      // Bright Amber
        private static readonly Color ColorReverse = new Color(0.92f, 0.38f, 0.12f, 0.95f);   // Orange
        private static readonly Color ColorYielding = new Color(0.18f, 0.78f, 0.35f, 0.95f);  // Green
        private static readonly Color ColorNormal = new Color(0.20f, 0.20f, 0.20f, 0.85f);    // Dark

        private void Awake()
        {
            EnsureCanvasSetup();
        }

        private void Start()
        {
            FindCamera();
        }

        private void FindCamera()
        {
            if (Camera.main != null)
                _mainCameraTransform = Camera.main.transform;
        }

        public void EnsureCanvasSetup()
        {
            if (billboardCanvas == null)
            {
                billboardCanvas = GetComponentInChildren<Canvas>(true);
            }

            if (billboardCanvas == null)
            {
                var canvasGo = new GameObject("OverheadCanvas");
                canvasGo.transform.SetParent(transform, false);
                canvasGo.transform.localPosition = localOffset;

                billboardCanvas = canvasGo.AddComponent<Canvas>();
                billboardCanvas.renderMode = RenderMode.WorldSpace;
                var scaler = canvasGo.AddComponent<CanvasScaler>();
                scaler.dynamicPixelsPerUnit = 10f;

                var rect = billboardCanvas.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(2.4f, 0.75f);
                rect.localScale = new Vector3(0.015f, 0.015f, 0.015f);

                // Background pill
                var bgGo = new GameObject("Background");
                bgGo.transform.SetParent(canvasGo.transform, false);
                var bgRect = bgGo.AddComponent<RectTransform>();
                bgRect.anchorMin = Vector2.zero;
                bgRect.anchorMax = Vector2.one;
                bgRect.sizeDelta = Vector2.zero;

                statusBackground = bgGo.AddComponent<Image>();
                statusBackground.color = ColorNormal;

                // Status text
                var textGo = new GameObject("StatusText");
                textGo.transform.SetParent(bgGo.transform, false);
                var textRect = textGo.AddComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.sizeDelta = Vector2.zero;

                statusText = textGo.AddComponent<TextMeshProUGUI>();
                statusText.alignment = TextAlignmentOptions.Center;
                statusText.fontSize = 22f;
                statusText.fontStyle = FontStyles.Bold;
                statusText.color = Color.white;
                statusText.text = "";
            }

            if (billboardCanvas != null)
            {
                billboardCanvas.gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (billboardCanvas == null || !billboardCanvas.gameObject.activeSelf) return;

            if (_mainCameraTransform == null) FindCamera();
            if (_mainCameraTransform != null)
            {
                // Billboard canvas to face main camera (keep vehicle transform unaffected)
                billboardCanvas.transform.rotation = _mainCameraTransform.rotation;
            }

            if (_displayTimer > 0f)
            {
                _displayTimer -= Time.deltaTime;
                if (_displayTimer <= 0f)
                {
                    billboardCanvas.gameObject.SetActive(false);
                }
            }

            if (_isPulsing && billboardCanvas.gameObject.activeSelf)
            {
                float scale = 0.015f * (1f + Mathf.Sin(Time.time * 12f) * 0.12f);
                billboardCanvas.transform.localScale = new Vector3(scale, scale, scale);
            }
        }

        public void ShowHorn(float duration = 2.0f)
        {
            EnsureCanvasSetup();
            if (statusText != null) statusText.text = "HORN! PEEP PEEP";
            if (statusBackground != null) statusBackground.color = ColorHorn;
            _displayTimer = duration;
            _isPulsing = true;
            if (billboardCanvas != null) billboardCanvas.gameObject.SetActive(true);
        }

        public void ShowReversing(float duration = 2.5f)
        {
            EnsureCanvasSetup();
            if (statusText != null) statusText.text = "< REVERSING TO BAY";
            if (statusBackground != null) statusBackground.color = ColorReverse;
            _displayTimer = duration;
            _isPulsing = false;
            if (billboardCanvas != null)
            {
                billboardCanvas.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);
                billboardCanvas.gameObject.SetActive(true);
            }
        }

        public void ShowYielding(float duration = 4.0f)
        {
            EnsureCanvasSetup();
            if (statusText != null) statusText.text = "YIELDING - PLEASE PASS";
            if (statusBackground != null) statusBackground.color = ColorYielding;
            _displayTimer = duration;
            _isPulsing = false;
            if (billboardCanvas != null)
            {
                billboardCanvas.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);
                billboardCanvas.gameObject.SetActive(true);
            }
        }

        public void Hide()
        {
            if (billboardCanvas != null) billboardCanvas.gameObject.SetActive(false);
            _isPulsing = false;
        }
    }
}
