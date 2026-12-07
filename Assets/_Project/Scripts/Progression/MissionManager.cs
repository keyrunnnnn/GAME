using System;
using System.Collections.Generic;
using UnityEngine;

namespace HillDrive.Progression
{
    /// <summary>
    /// Evaluates mission progress and grants coin/XP rewards on completion.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        private static MissionManager _instance;
        public static MissionManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<MissionManager>();
                    if (_instance == null)
                    {
                        var go = new GameObject("MissionManager");
                        _instance = go.AddComponent<MissionManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        public List<MissionConfigSO> Missions { get; private set; } = new List<MissionConfigSO>();
        public event Action<MissionConfigSO> OnMissionCompleted;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            LoadMissions();
        }

        public void LoadMissions()
        {
            Missions.Clear();
            var loaded = Resources.LoadAll<MissionConfigSO>("Missions");
            if (loaded != null && loaded.Length > 0)
            {
                Missions.AddRange(loaded);
            }
        }

        public void RecordRouteCompleted(string sceneName, float completionSeconds, int respawnCount)
        {
            var prog = PlayerProgressionManager.Instance;
            if (prog == null) return;

            for (int i = 0; i < Missions.Count; i++)
            {
                var m = Missions[i];
                if (m == null) continue;
                if (!string.IsNullOrEmpty(m.targetSceneName) &&
                    !string.Equals(m.targetSceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                    continue;

                var entry = prog.GetOrCreateMissionProgress(m.missionId);
                if (entry.completed) continue;

                bool passed = false;
                switch (m.missionType)
                {
                    case MissionType.CompleteRoute:
                        entry.currentValue = 1f;
                        passed = true;
                        break;
                    case MissionType.TimeTrial:
                        if (completionSeconds > 0f && completionSeconds <= m.targetValue)
                        {
                            entry.currentValue = completionSeconds;
                            passed = true;
                        }
                        break;
                    case MissionType.NoFallClimb:
                        if (respawnCount == 0)
                        {
                            entry.currentValue = 1f;
                            passed = true;
                        }
                        break;
                }

                if (passed)
                {
                    CompleteAndReward(m, entry, prog);
                }
            }

            prog.Save();
        }

        public void RecordDistance(float deltaKm)
        {
            if (deltaKm <= 0f) return;
            var prog = PlayerProgressionManager.Instance;
            if (prog == null) return;

            for (int i = 0; i < Missions.Count; i++)
            {
                var m = Missions[i];
                if (m == null || m.missionType != MissionType.DistanceMilestone) continue;

                var entry = prog.GetOrCreateMissionProgress(m.missionId);
                if (entry.completed) continue;

                entry.currentValue = prog.TotalDistanceKm;
                if (entry.currentValue >= m.targetValue)
                {
                    CompleteAndReward(m, entry, prog);
                }
            }
        }

        private void CompleteAndReward(MissionConfigSO mission, MissionProgressEntry entry, PlayerProgressionManager prog)
        {
            entry.completed = true;
            entry.claimed = true;
            prog.AddCoins(mission.rewardCoins);
            prog.AddXP(mission.rewardXP);
            OnMissionCompleted?.Invoke(mission);
        }
    }
}
