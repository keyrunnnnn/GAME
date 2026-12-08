#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections.Generic;
using HillDrive.Environment;
using HillDrive.Gameplay;
using HillDrive.Gameplay.Traffic;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.Core
{
    /// <summary>
    /// Part A: Non-destructive Clean-Road Test Mode.
    /// Caches scene obstructions once on load and toggles SetActive/enabled cleanly without deleting objects.
    /// </summary>
    public static class GameplayTestMode
    {
        private const string PrefCleanRoad = "HD_CleanRoad_Master_v2";
        private const string PrefRoadblocks = "HD_CleanRoad_Roadblocks_v2";
        private const string PrefHazards = "HD_CleanRoad_Hazards_v2";
        private const string PrefLivestock = "HD_CleanRoad_Livestock_v2";
        private const string PrefTraffic = "HD_CleanRoad_Traffic_v2";
        private const string PrefBarrierCols = "HD_CleanRoad_BarrierCols";
        private const string PrefWaterDrag = "HD_CleanRoad_WaterDrag";

        private static bool _loaded;
        private static bool _cleanRoad = false;
        private static bool _hideRoadblocks = false;
        private static bool _disableHazards = false;
        private static bool _hideLivestock = false;
        private static bool _disableTraffic = false;
        private static bool _disableBarrierColliders = false;
        private static bool _enableWaterDrag = true;

        public static bool CleanRoad
        {
            get { EnsureLoaded(); return _cleanRoad; }
            set
            {
                EnsureLoaded();
                _cleanRoad = value;
                _hideRoadblocks = value;
                _disableHazards = value;
                _hideLivestock = value;
                _disableTraffic = value;
                SaveFlags();
                GameplayTestModeRegistry.Instance?.ApplyAll();
            }
        }

        public static bool HideRoadblocks
        {
            get { EnsureLoaded(); return _hideRoadblocks; }
            set { EnsureLoaded(); _hideRoadblocks = value; SaveFlags(); GameplayTestModeRegistry.Instance?.ApplyAll(); }
        }

        public static bool DisableHazards
        {
            get { EnsureLoaded(); return _disableHazards; }
            set { EnsureLoaded(); _disableHazards = value; SaveFlags(); GameplayTestModeRegistry.Instance?.ApplyAll(); }
        }

        public static bool HideLivestock
        {
            get { EnsureLoaded(); return _hideLivestock; }
            set { EnsureLoaded(); _hideLivestock = value; SaveFlags(); GameplayTestModeRegistry.Instance?.ApplyAll(); }
        }

        public static bool DisableTraffic
        {
            get { EnsureLoaded(); return _disableTraffic; }
            set { EnsureLoaded(); _disableTraffic = value; SaveFlags(); GameplayTestModeRegistry.Instance?.ApplyAll(); }
        }

        public static bool DisableBarrierColliders
        {
            get { EnsureLoaded(); return _disableBarrierColliders; }
            set { EnsureLoaded(); _disableBarrierColliders = value; SaveFlags(); GameplayTestModeRegistry.Instance?.ApplyAll(); }
        }

        public static bool EnableWaterDrag
        {
            get { EnsureLoaded(); return _enableWaterDrag; }
            set { EnsureLoaded(); _enableWaterDrag = value; SaveFlags(); GameplayTestModeRegistry.Instance?.ApplyAll(); }
        }

        public static bool IsAnyCleanOverrideActive =>
            CleanRoad || HideRoadblocks || DisableHazards || HideLivestock || DisableTraffic || DisableBarrierColliders || !EnableWaterDrag;

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            _cleanRoad = PlayerPrefs.GetInt(PrefCleanRoad, 0) == 1;
            _hideRoadblocks = PlayerPrefs.GetInt(PrefRoadblocks, _cleanRoad ? 1 : 0) == 1;
            _disableHazards = PlayerPrefs.GetInt(PrefHazards, _cleanRoad ? 1 : 0) == 1;
            _hideLivestock = PlayerPrefs.GetInt(PrefLivestock, _cleanRoad ? 1 : 0) == 1;
            _disableTraffic = PlayerPrefs.GetInt(PrefTraffic, _cleanRoad ? 1 : 0) == 1;
            _disableBarrierColliders = PlayerPrefs.GetInt(PrefBarrierCols, 0) == 1;
            _enableWaterDrag = PlayerPrefs.GetInt(PrefWaterDrag, 1) == 1;
        }

        private static void SaveFlags()
        {
            PlayerPrefs.SetInt(PrefCleanRoad, _cleanRoad ? 1 : 0);
            PlayerPrefs.SetInt(PrefRoadblocks, _hideRoadblocks ? 1 : 0);
            PlayerPrefs.SetInt(PrefHazards, _disableHazards ? 1 : 0);
            PlayerPrefs.SetInt(PrefLivestock, _hideLivestock ? 1 : 0);
            PlayerPrefs.SetInt(PrefTraffic, _disableTraffic ? 1 : 0);
            PlayerPrefs.SetInt(PrefBarrierCols, _disableBarrierColliders ? 1 : 0);
            PlayerPrefs.SetInt(PrefWaterDrag, _enableWaterDrag ? 1 : 0);
            GameSettings.MarkDirty();
        }
    }

    /// <summary>
    /// Scene-level non-destructive registry for GameplayTestMode. Scans once on Awake, zero Update allocs.
    /// </summary>
    public class GameplayTestModeRegistry : MonoBehaviour
    {
        public static GameplayTestModeRegistry Instance { get; private set; }

        private struct GoEntry { public GameObject go; public bool origActive; }
        private struct ColEntry { public Collider col; public bool origEnabled; }
        private struct BehEntry { public Behaviour beh; public bool origEnabled; }

        private readonly List<GoEntry> _roadblocks = new List<GoEntry>(32);
        private readonly List<ColEntry> _hazardCols = new List<ColEntry>(8);
        private readonly List<BehEntry> _hazardScripts = new List<BehEntry>(8);
        private readonly List<GoEntry> _livestock = new List<GoEntry>(16);
        private readonly List<BehEntry> _trafficManagers = new List<BehEntry>(4);
        private readonly List<GoEntry> _trafficAgents = new List<GoEntry>(16);
        private readonly List<ColEntry> _barrierCols = new List<ColEntry>(512);
        private readonly List<ColEntry> _waterCols = new List<ColEntry>(4);
        private readonly List<BehEntry> _waterHandlers = new List<BehEntry>(2);

        private GUIStyle _bannerStyle;

        public int RoadblockCount => _roadblocks.Count;
        public int HazardCount => _hazardScripts.Count;
        public int LivestockCount => _livestock.Count;
        public int TrafficCount => _trafficManagers.Count + _trafficAgents.Count;
        public int BarrierColliderCount => _barrierCols.Count;
        public int WaterVolumeCount => _waterCols.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachIfGameplay()
        {
            var car = FindAnyObjectByType<CarController>();
            if (car == null || Instance != null) return;
            var go = new GameObject("GameplayTestModeRegistry");
            go.AddComponent<GameplayTestModeRegistry>();
        }

        private void Awake()
        {
            Instance = this;
            CacheSceneObjects();
            ApplyAll();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void CacheSceneObjects()
        {
            _roadblocks.Clear();
            _hazardCols.Clear();
            _hazardScripts.Clear();
            _livestock.Clear();
            _trafficManagers.Clear();
            _trafficAgents.Clear();
            _barrierCols.Clear();
            _waterCols.Clear();
            _waterHandlers.Clear();

            // 1. Roadblocks / Landslides / Boulders + 5. Barrier/Parapet/Curb colliders
            foreach (var tr in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string n = tr.name;
                if (n.Contains("Roadblock") || n.Contains("Landslide") || n.Contains("Debris") || n.Contains("Boulder"))
                {
                    _roadblocks.Add(new GoEntry { go = tr.gameObject, origActive = tr.gameObject.activeSelf });
                }

                if (n.Contains("Barrier") || n.Contains("Parapet") || n.Contains("GuardRail") || n.Contains("Curb"))
                {
                    var col = tr.GetComponent<Collider>();
                    if (col != null)
                        _barrierCols.Add(new ColEntry { col = col, origEnabled = col.enabled });
                }
            }

            // 2. Broken-road / mud hazards (keep visuals, toggle trigger collider + script)
            foreach (var hz in FindObjectsByType<RoadHazardZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                _hazardScripts.Add(new BehEntry { beh = hz, origEnabled = hz.enabled });
                var col = hz.GetComponent<Collider>();
                if (col != null) _hazardCols.Add(new ColEntry { col = col, origEnabled = col.enabled });
            }

            // 3. Roadside livestock
            foreach (var ls in FindObjectsByType<RoadsideLivestock>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                _livestock.Add(new GoEntry { go = ls.gameObject, origActive = ls.gameObject.activeSelf });
            }

            // 4. AI traffic
            foreach (var ed in FindObjectsByType<EncounterDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                _trafficManagers.Add(new BehEntry { beh = ed, origEnabled = ed.enabled });
            foreach (var sm in FindObjectsByType<SingleLaneTrafficManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                _trafficManagers.Add(new BehEntry { beh = sm, origEnabled = sm.enabled });
            foreach (var oc in FindObjectsByType<OncomingTrafficCar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                _trafficAgents.Add(new GoEntry { go = oc.gameObject, origActive = oc.gameObject.activeSelf });

            // 6. Water crossing drag
            foreach (var wv in FindObjectsByType<WaterCrossingVolume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var col = wv.GetComponent<Collider>();
                if (col != null) _waterCols.Add(new ColEntry { col = col, origEnabled = col.enabled });
            }
            foreach (var wh in FindObjectsByType<WaterWadingHandler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                _waterHandlers.Add(new BehEntry { beh = wh, origEnabled = wh.enabled });
            }
        }

        public void ApplyAll()
        {
            bool hideRb = GameplayTestMode.HideRoadblocks;
            for (int i = 0; i < _roadblocks.Count; i++)
            {
                if (_roadblocks[i].go != null)
                    _roadblocks[i].go.SetActive(!hideRb && _roadblocks[i].origActive);
            }

            bool disHz = GameplayTestMode.DisableHazards;
            for (int i = 0; i < _hazardScripts.Count; i++)
            {
                if (_hazardScripts[i].beh != null)
                    _hazardScripts[i].beh.enabled = !disHz && _hazardScripts[i].origEnabled;
            }
            for (int i = 0; i < _hazardCols.Count; i++)
            {
                if (_hazardCols[i].col != null)
                    _hazardCols[i].col.enabled = !disHz && _hazardCols[i].origEnabled;
            }

            bool hideLs = GameplayTestMode.HideLivestock;
            for (int i = 0; i < _livestock.Count; i++)
            {
                if (_livestock[i].go != null)
                    _livestock[i].go.SetActive(!hideLs && _livestock[i].origActive);
            }

            bool disTr = GameplayTestMode.DisableTraffic;
            for (int i = 0; i < _trafficManagers.Count; i++)
            {
                if (_trafficManagers[i].beh != null)
                    _trafficManagers[i].beh.enabled = !disTr && _trafficManagers[i].origEnabled;
            }
            for (int i = 0; i < _trafficAgents.Count; i++)
            {
                if (_trafficAgents[i].go != null)
                    _trafficAgents[i].go.SetActive(!disTr && _trafficAgents[i].origActive);
            }
            var activeKin = KinematicTrafficAgent.ActiveAgents;
            for (int i = activeKin.Count - 1; i >= 0; i--)
            {
                if (activeKin[i] != null)
                    activeKin[i].gameObject.SetActive(!disTr);
            }

            bool disBar = GameplayTestMode.DisableBarrierColliders;
            for (int i = 0; i < _barrierCols.Count; i++)
            {
                if (_barrierCols[i].col != null)
                    _barrierCols[i].col.enabled = !disBar && _barrierCols[i].origEnabled;
            }

            bool waterOn = GameplayTestMode.EnableWaterDrag;
            for (int i = 0; i < _waterCols.Count; i++)
            {
                if (_waterCols[i].col != null)
                    _waterCols[i].col.enabled = waterOn && _waterCols[i].origEnabled;
            }
            for (int i = 0; i < _waterHandlers.Count; i++)
            {
                if (_waterHandlers[i].beh != null)
                    _waterHandlers[i].beh.enabled = waterOn && _waterHandlers[i].origEnabled;
            }

            Debug.Log($"[HD/TestMode] CleanRoad={GameplayTestMode.CleanRoad} (RoadblocksOff={hideRb}[{_roadblocks.Count}], HazardsOff={disHz}[{_hazardScripts.Count}], LivestockOff={hideLs}[{_livestock.Count}], TrafficOff={disTr}[{_trafficManagers.Count}], BarrierColsOff={disBar}[{_barrierCols.Count}], WaterDragOn={waterOn}[{_waterCols.Count}])");
        }

        private void OnGUI()
        {
            if (!GameplayTestMode.IsAnyCleanOverrideActive) return;

            if (_bannerStyle == null)
            {
                _bannerStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _bannerStyle.normal.textColor = new Color(1f, 0.9f, 0.25f);
            }

            GUI.Box(new Rect(Screen.width * 0.5f - 105f, 8f, 210f, 24f), "TEST MODE: CLEAN ROAD", _bannerStyle);
        }
    }
}
#endif
