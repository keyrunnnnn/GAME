using HillDrive.Gameplay.Traffic;
using HillDrive.Vehicle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillDrive.UI
{
    /// <summary>
    /// Lightweight zero-GC heading-up Mountain Radar showing upcoming road curvature,
    /// nearest passing bays (green), and oncoming/same-direction traffic (red/cyan).
    /// </summary>
    public class MountainMiniMapUI : MonoBehaviour
    {
        private const float RadarRangeMeters = 180f;
        private const float RadarRadiusPx = 74f;
        private const int RoadDotCount = 14;
        private const int TrafficDotCount = 8;
        private const int BayDotCount = 4;

        private CarController _car;
        private RoadData _roadData;
        private EncounterDirector _director;

        private RectTransform _radarRoot;
        private RectTransform[] _roadDots;
        private RectTransform[] _trafficDots;
        private Image[] _trafficDotImgs;
        private RectTransform[] _bayDots;
        private TextMeshProUGUI _headerLabel;
        private float _nextUpdateTime;

        public void BindCar(CarController car)
        {
            _car = car;
        }

        private void Start()
        {
            if (_car == null) _car = FindAnyObjectByType<CarController>();
            _roadData = FindAnyObjectByType<RoadData>();
            _director = FindAnyObjectByType<EncounterDirector>();
            BuildUi();
        }

        private void BuildUi()
        {
            if (_radarRoot != null) return;
            var canvas = GetComponentInParent<Canvas>() ?? FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            var rootGo = new GameObject("MountainRadarPanel", typeof(RectTransform), typeof(Image));
            rootGo.transform.SetParent(canvas.transform, false);
            _radarRoot = rootGo.GetComponent<RectTransform>();
            _radarRoot.anchorMin = new Vector2(0f, 1f);
            _radarRoot.anchorMax = new Vector2(0f, 1f);
            _radarRoot.pivot = new Vector2(0f, 1f);
            _radarRoot.anchoredPosition = new Vector2(22f, -120f);
            _radarRoot.sizeDelta = new Vector2(168f, 168f);
            var bg = rootGo.GetComponent<Image>();
            bg.color = new Color(0.05f, 0.08f, 0.13f, 0.80f);
            bg.raycastTarget = false;

            var lblGo = new GameObject("RadarTitle", typeof(RectTransform));
            lblGo.transform.SetParent(_radarRoot, false);
            var lRt = lblGo.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 1f); lRt.anchorMax = new Vector2(1f, 1f);
            lRt.pivot = new Vector2(0.5f, 1f);
            lRt.anchoredPosition = new Vector2(0f, -2f);
            lRt.sizeDelta = new Vector2(0f, 20f);
            _headerLabel = lblGo.AddComponent<TextMeshProUGUI>();
            _headerLabel.text = "ROUTE RADAR";
            _headerLabel.fontSize = 11f;
            _headerLabel.fontStyle = FontStyles.Bold;
            _headerLabel.alignment = TextAlignmentOptions.Center;
            _headerLabel.color = new Color(0.75f, 0.85f, 0.96f, 0.90f);
            _headerLabel.raycastTarget = false;

            _roadDots = new RectTransform[RoadDotCount];
            for (int i = 0; i < RoadDotCount; i++)
                _roadDots[i] = CreateDot($"Road_{i}", new Color(0.85f, 0.88f, 0.92f, 0.75f), 6f);

            _bayDots = new RectTransform[BayDotCount];
            for (int i = 0; i < BayDotCount; i++)
                _bayDots[i] = CreateDot($"Bay_{i}", new Color(0.22f, 0.90f, 0.45f, 0.95f), 9f);

            _trafficDots = new RectTransform[TrafficDotCount];
            _trafficDotImgs = new Image[TrafficDotCount];
            for (int i = 0; i < TrafficDotCount; i++)
            {
                _trafficDots[i] = CreateDot($"Traffic_{i}", new Color(0.96f, 0.25f, 0.20f, 1f), 10f);
                _trafficDotImgs[i] = _trafficDots[i].GetComponent<Image>();
            }

            // Center player indicator
            var playerDot = CreateDot("PlayerCenter", new Color(0.98f, 0.76f, 0.16f, 1f), 12f);
            playerDot.anchoredPosition = Vector2.zero;
        }

        private RectTransform CreateDot(string name, Color col, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_radarRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return rt;
        }

        private void Update()
        {
            if (_radarRoot == null || _car == null || _roadData == null || _roadData.TotalLength < 10f) return;
            if (Time.unscaledTime < _nextUpdateTime) return;
            _nextUpdateTime = Time.unscaledTime + 0.08f;

            Vector3 carPos = _car.transform.position;
            Vector3 fwd = _car.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

            float playerS = _roadData.ProjectToSplineS(carPos);

            // 1. Upcoming road spline samples (-30m behind to +165m ahead)
            for (int i = 0; i < RoadDotCount; i++)
            {
                float s = Mathf.Clamp(playerS - 25f + i * 14f, 0f, _roadData.TotalLength);
                _roadData.EvaluateAtS(s, out Vector3 wp, out _, out _, out _);
                PlaceRadarDot(_roadDots[i], wp - carPos, right, fwd);
            }

            // 2. Nearest Passing Bays
            int bayUsed = 0;
            var bays = _roadData.PassingBays;
            if (bays != null)
            {
                for (int i = 0; i < bays.Count && bayUsed < BayDotCount; i++)
                {
                    if (Mathf.Abs(bays[i].sCenter - playerS) <= RadarRangeMeters)
                    {
                        PlaceRadarDot(_bayDots[bayUsed++], bays[i].centerPosition - carPos, right, fwd);
                    }
                }
            }
            for (int i = bayUsed; i < BayDotCount; i++) _bayDots[i].gameObject.SetActive(false);

            // 3. Active Traffic Agents
            int trafUsed = 0;
            if (_director != null && _director.ActiveAgents != null)
            {
                for (int i = 0; i < _director.ActiveAgents.Count && trafUsed < TrafficDotCount; i++)
                {
                    var ag = _director.ActiveAgents[i];
                    if (ag == null || !ag.gameObject.activeInHierarchy) continue;
                    Vector3 delta = ag.transform.position - carPos;
                    if (delta.sqrMagnitude <= RadarRangeMeters * RadarRangeMeters)
                    {
                        _trafficDotImgs[trafUsed].color = ag.TravelDirection < 0
                            ? new Color(0.98f, 0.24f, 0.18f, 1f)  // Oncoming = Red
                            : new Color(0.20f, 0.80f, 0.96f, 1f); // Same-dir = Cyan
                        PlaceRadarDot(_trafficDots[trafUsed++], delta, right, fwd);
                    }
                }
            }
            for (int i = trafUsed; i < TrafficDotCount; i++) _trafficDots[i].gameObject.SetActive(false);
        }

        private void PlaceRadarDot(RectTransform dot, Vector3 worldDelta, Vector3 right, Vector3 fwd)
        {
            float lx = Vector3.Dot(worldDelta, right) / RadarRangeMeters;
            float ly = Vector3.Dot(worldDelta, fwd) / RadarRangeMeters;
            Vector2 p = new Vector2(lx, ly);
            if (p.sqrMagnitude > 0.95f)
            {
                dot.gameObject.SetActive(false);
                return;
            }
            dot.gameObject.SetActive(true);
            dot.anchoredPosition = p * RadarRadiusPx;
        }
    }
}
