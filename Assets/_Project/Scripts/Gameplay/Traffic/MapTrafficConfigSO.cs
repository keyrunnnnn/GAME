using UnityEngine;

namespace HillDrive.Gameplay.Traffic
{
    /// <summary>
    /// Per-map traffic configuration asset for the canonical EncounterDirector system.
    /// </summary>
    [CreateAssetMenu(fileName = "MapTrafficConfig", menuName = "HillDrive/Traffic/Map Traffic Config")]
    public class MapTrafficConfigSO : ScriptableObject
    {
        [Header("Density & Active Limits")]
        [Range(0.1f, 2.0f)] public float trafficDensity = 1.0f;
        [Range(1, 16)] public int maxActiveTraffic = 6;
        [Range(0f, 1f)] public float oncomingPercentage = 0.75f;

        [Header("Speed & Following (km/h & meters)")]
        public float minSpeedKmh = 18f;
        public float maxSpeedKmh = 38f;
        public float followingDistanceMeters = 16f;

        [Header("Spawn & Despawn Distances (meters)")]
        public float spawnDistanceMeters = 165f;
        public float despawnDistanceMeters = 220f;
    }
}
