using HillDrive.Vehicle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillDrive.UI
{
    /// <summary>
    /// Lightweight mobile-safe Reverse Assist HUD that appears only while reversing,
    /// showing live rear obstacle clearance distance & proximity color bar without extra camera passes.
    /// </summary>
    public class ReverseAssistUI : MonoBehaviour
    {
        private const float MaxSensorRange = 10f;

        private CarController _car;
        private GameObject _panelRoot;
        private Image _fillBar;
        private TextMeshProUGUI _statusLabel;
        private float _nextSampleTime;

        public void BindCar(CarController car)
        {
            _car = car;
        }

        private void Start()
        {
            if (_car == null) _car = FindAnyObjectByType<CarController>();
            BuildUi();
        }

        private void BuildUi()
        {
            if (_panelRoot != null) return;
            var canvas = GetComponentInParent<Canvas>() ?? FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            _panelRoot = new GameObject("ReverseAssistPanel", typeof(RectTransform), typeof(Image));
            _panelRoot.transform.SetParent(canvas.transform, false);
            var rt = _panelRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 34f);
            rt.sizeDelta = new Vector2(340f, 52f);
            var bg = _panelRoot.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.12f, 0.88f);
            bg.raycastTarget = false;

            var barBg = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(_panelRoot.transform, false);
            var bRt = barBg.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0f); bRt.anchorMax = new Vector2(1f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(0f, 6f);
            bRt.sizeDelta = new Vector2(-20f, 10f);
            barBg.GetComponent<Image>().color = new Color(0.18f, 0.22f, 0.28f, 1f);
            barBg.GetComponent<Image>().raycastTarget = false;

            var fillGo = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barBg.transform, false);
            var fRt = fillGo.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            _fillBar = fillGo.GetComponent<Image>();
            _fillBar.type = Image.Type.Filled;
            _fillBar.fillMethod = Image.FillMethod.Horizontal;
            _fillBar.color = new Color(0.22f, 0.85f, 0.42f, 1f);
            _fillBar.raycastTarget = false;

            var lblGo = new GameObject("Status", typeof(RectTransform));
            lblGo.transform.SetParent(_panelRoot.transform, false);
            var lRt = lblGo.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 1f); lRt.anchorMax = new Vector2(1f, 1f);
            lRt.pivot = new Vector2(0.5f, 1f);
            lRt.anchoredPosition = new Vector2(0f, -4f);
            lRt.sizeDelta = new Vector2(-16f, 28f);
            _statusLabel = lblGo.AddComponent<TextMeshProUGUI>();
            _statusLabel.fontSize = 16f;
            _statusLabel.fontStyle = FontStyles.Bold;
            _statusLabel.alignment = TextAlignmentOptions.Center;
            _statusLabel.color = Color.white;
            _statusLabel.raycastTarget = false;

            _panelRoot.SetActive(false);
        }

        private void Update()
        {
            if (_panelRoot == null || _car == null) return;
            bool show = _car.IsReversing;
            if (_panelRoot.activeSelf != show)
                _panelRoot.SetActive(show);

            if (!show || Time.unscaledTime < _nextSampleTime) return;
            _nextSampleTime = Time.unscaledTime + 0.066f;

            Transform ct = _car.transform;
            Vector3 rearDir = -ct.forward;
            float minDist = MaxSensorRange;

            for (int lane = -1; lane <= 1; lane++)
            {
                Vector3 origin = ct.position + ct.up * 0.75f - ct.forward * 2.15f + ct.right * (lane * 0.72f);
                if (Physics.Raycast(origin, rearDir, out RaycastHit hit, MaxSensorRange))
                {
                    if (!hit.transform.IsChildOf(ct) && hit.distance < minDist)
                        minDist = hit.distance;
                }
            }

            float closeness = 1f - Mathf.Clamp01(minDist / MaxSensorRange);
            _fillBar.fillAmount = Mathf.Max(0.08f, closeness);

            if (minDist >= MaxSensorRange - 0.1f)
            {
                _fillBar.color = new Color(0.22f, 0.85f, 0.42f, 1f);
                _statusLabel.text = "REVERSE ASSIST  •  REAR CLEAR";
            }
            else if (minDist > 3.5f)
            {
                _fillBar.color = new Color(0.95f, 0.72f, 0.16f, 1f);
                _statusLabel.text = $"REVERSE ASSIST  •  {minDist:F1}m";
            }
            else
            {
                _fillBar.color = new Color(0.96f, 0.22f, 0.18f, 1f);
                _statusLabel.text = $"CAUTION REAR  •  {minDist:F1}m";
            }
        }
    }
}
