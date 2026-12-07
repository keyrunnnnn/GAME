using UnityEngine;

namespace HillDrive.Audio
{
    public enum EngineCharacterType
    {
        SmallPetrol,   // Alto, Gypsy, Jimny
        TurboDiesel,   // Bolero, Thar, ScorpioN, Safari, Hilux, Fortuner, Duster
        HeavyV8        // G63, Raptor, Wrangler
    }

    /// <summary>
    /// Per-vehicle audio configuration ScriptableObject.
    /// Supports distinct RPM ranges, pitch curves, volumes, and reusable/custom AudioClips.
    /// </summary>
    [CreateAssetMenu(fileName = "VehicleAudioConfig", menuName = "HillDrive/Audio/Vehicle Audio Config")]
    public class VehicleAudioConfigSO : ScriptableObject
    {
        [Header("Identity & Character")]
        public string carId;
        public EngineCharacterType characterType = EngineCharacterType.TurboDiesel;
        public bool usesGenericPlaceholderClip = true;

        [Header("RPM & Pitch Tuning")]
        public float idleRpm = 850f;
        public float maxRpm = 6200f;
        public float minPitch = 0.72f;
        public float maxPitch = 2.05f;
        [Range(0.1f, 1.5f)] public float engineVolume = 0.75f;
        [Range(0f, 0.35f)] public float throttleLoadBoost = 0.18f;

        [Header("Engine & Driving Clips")]
        public AudioClip idleOrLowClip;
        public AudioClip highRpmClip;
        public AudioClip ignitionClip;
        public AudioClip gearShiftClip;
        public AudioClip brakeSkidClip;
        public AudioClip gravelDirtClip;
        public AudioClip hornClip;
    }
}
