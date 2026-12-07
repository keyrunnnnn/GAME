using UnityEngine;

namespace HillDrive.Progression
{
    public enum MissionType
    {
        CompleteRoute = 0,
        TimeTrial = 1,
        NoFallClimb = 2,
        DistanceMilestone = 3
    }

    [CreateAssetMenu(fileName = "Mission_New", menuName = "HillDrive/Mission Config")]
    public class MissionConfigSO : ScriptableObject
    {
        public string missionId = "mission_first_summit";
        public string title = "First Summit";
        [TextArea(2, 3)]
        public string description = "Complete any mountain route to the summit.";
        public MissionType missionType = MissionType.CompleteRoute;
        [Tooltip("Optional scene name filter. Leave empty to match any route.")]
        public string targetSceneName = "";
        [Tooltip("Target value: seconds for TimeTrial, km for DistanceMilestone, 1 for CompleteRoute/NoFallClimb.")]
        public float targetValue = 1f;
        public int rewardCoins = 250;
        public int rewardXP = 200;
    }
}
