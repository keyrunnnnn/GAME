using System.Collections;
using HillDrive.Vehicle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillDrive.UI
{
    /// <summary>
    /// Phase 3: Cliff-Edge HUD warning badge, edge danger border vignette,
    /// and full-screen black fade transition for fall recovery.
    /// </summary>
    public class CliffEdgeHudUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SurfaceDetector surfaceDetector;
        [SerializeField] private CanvasGroup screenFadeCanvasGroup;
        [SerializeField] private GameObject warningPanelRoot;
        [SerializeField] private TextMeshProUGUI warningText;
        [SerializeField] private Image warningBorderVignette;

        [Header("Pulsing Colors")]
        [SerializeField] private Color cautionColor = new Color(1f, 0.72f, 0.12f, 0.95f);
        [SerializeField] private Color dangerColor = new Color(0.95f, 0.18f, 0.18f, 0.98f);

        private Coroutine _fadeRoutine;

        private void Awake()
        {
            if (surfaceDetector == null)
            {
                surfaceDetector = FindAnyObjectByType<SurfaceDetector>();
            }

            if (screenFadeCanvasGroup != null)
            {
                screenFadeCanvasGroup.alpha = 0f;
                screenFadeCanvasGroup.blocksRaycasts = false;
            }

            if (warningPanelRoot != null)
            {
                warningPanelRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            SurfaceDetector.OnScreenFadeOutRequested = FadeOut;
            SurfaceDetector.OnScreenFadeInRequested = FadeIn;

            if (surfaceDetector != null)
            {
                surfaceDetector.OnEdgeWarningChanged += HandleWarningChanged;
            }
        }

        private void OnDisable()
        {
            if (SurfaceDetector.OnScreenFadeOutRequested == FadeOut)
                SurfaceDetector.OnScreenFadeOutRequested = null;
            if (SurfaceDetector.OnScreenFadeInRequested == FadeIn)
                SurfaceDetector.OnScreenFadeInRequested = null;

            if (surfaceDetector != null)
            {
                surfaceDetector.OnEdgeWarningChanged -= HandleWarningChanged;
            }
        }

        public void BindSurfaceDetector(SurfaceDetector detector)
        {
            if (surfaceDetector != null)
            {
                surfaceDetector.OnEdgeWarningChanged -= HandleWarningChanged;
            }

            surfaceDetector = detector;

            if (surfaceDetector != null && isEnabled)
            {
                surfaceDetector.OnEdgeWarningChanged += HandleWarningChanged;
            }
        }

        private bool isEnabled => isActiveAndEnabled;

        private void Update()
        {
            if (surfaceDetector == null) return;

            // Update warning visuals and pulsing color if active
            if (surfaceDetector.IsWarningActive)
            {
                if (warningPanelRoot != null && !warningPanelRoot.activeSelf)
                    warningPanelRoot.SetActive(true);

                bool isDanger = surfaceDetector.HasLostSupport || surfaceDetector.IsFalling || surfaceDetector.AreTwoWheelsSameSideOffEdge;
                Color targetCol = isDanger ? dangerColor : cautionColor;

                float pulse = 0.75f + Mathf.PingPong(Time.unscaledTime * 4.5f, 0.25f);

                if (warningText != null)
                {
                    warningText.text = surfaceDetector.CurrentWarningMessage;
                    warningText.color = targetCol;
                }

                // Priority 0.4: Disabled full-screen warning vignette flashes permanently
                if (warningBorderVignette != null && warningBorderVignette.gameObject.activeSelf)
                {
                    warningBorderVignette.gameObject.SetActive(false);
                }
            }
            else
            {
                if (warningPanelRoot != null && warningPanelRoot.activeSelf)
                    warningPanelRoot.SetActive(false);

                if (warningBorderVignette != null && warningBorderVignette.gameObject.activeSelf)
                    warningBorderVignette.gameObject.SetActive(false);
            }
        }

        private void HandleWarningChanged(bool isWarning, string message)
        {
            if (warningPanelRoot != null)
                warningPanelRoot.SetActive(isWarning);

            if (warningText != null && isWarning)
                warningText.text = message;
        }

        /// <summary>
        /// Fades screen to solid black over the given duration.
        /// </summary>
        public IEnumerator FadeOut(float duration)
        {
            if (screenFadeCanvasGroup == null) yield break;
            screenFadeCanvasGroup.blocksRaycasts = true;

            float elapsed = 0f;
            float startAlpha = screenFadeCanvasGroup.alpha;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                screenFadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, 1f, elapsed / duration);
                yield return null;
            }

            screenFadeCanvasGroup.alpha = 1f;
        }

        /// <summary>
        /// Fades screen from solid black back to transparent over the given duration.
        /// </summary>
        public IEnumerator FadeIn(float duration)
        {
            if (screenFadeCanvasGroup == null) yield break;

            float elapsed = 0f;
            float startAlpha = screenFadeCanvasGroup.alpha;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                screenFadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / duration);
                yield return null;
            }

            screenFadeCanvasGroup.alpha = 0f;
            screenFadeCanvasGroup.blocksRaycasts = false;
        }
    }
}
