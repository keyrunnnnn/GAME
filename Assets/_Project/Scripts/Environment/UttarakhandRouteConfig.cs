using UnityEngine;

namespace HillDrive.Environment
{
    /// <summary>
    /// Fully Inspector-exposed configuration for the realistic Himalayan "UttarakhandRoute" map.
    /// Controls topography heights, road physical properties, atmospheric lighting, river gorge,
    /// traffic parameters, and mobile performance limits.
    /// </summary>
    public class UttarakhandRouteConfig : MonoBehaviour
    {
        [Header("Route & Elevation Profiles (Meters)")]
        [Tooltip("Starting altitude ASL in meters (e.g. Alaknanda canyon base near Byasi).")]
        public float startElevationMeters = 38f;

        [Tooltip("Ridge 1 Crest elevation ASL in meters.")]
        public float ridge1CrestElevationMeters = 170f;

        [Tooltip("Valley 1 low point river canyon elevation in meters.")]
        public float valley1ElevationMeters = 115f;

        [Tooltip("Ridge 2 Crest elevation ASL in meters.")]
        public float ridge2CrestElevationMeters = 305f;

        [Tooltip("Valley 2 low point gorge elevation in meters.")]
        public float valley2ElevationMeters = 225f;

        [Tooltip("Summit finish pass altitude ASL in meters (high mountain ridge).")]
        public float summitElevationMeters = 440f;

        [Tooltip("Total approximate road corridor length in kilometers.")]
        public float routeLengthKm = 7.35f;

        [Tooltip("Depth of the steep river canyon below the road (meters).")]
        public float riverCanyonDepthMeters = 72f;

        [Tooltip("Height threshold below road before auto-respawn triggers.")]
        public float cliffDropRecoveryMeters = 22f;

        /// <summary>
        /// Phase 6: ~35% of the route has sheer vertical cliff cuts with no sloped shoulder;
        /// the remaining ~65% has a sloped gravel shoulder.
        /// </summary>
        public static bool IsSheerCutNormalized(float t)
        {
            return (t >= 0.14f && t <= 0.25f)
                || (t >= 0.45f && t <= 0.57f)
                || (t >= 0.76f && t <= 0.88f);
        }

        [Header("Hillside Carving & Topography")]
        [Tooltip("Slope ratio of uphill cut rock face (rise / run).")]
        public float hillsideCutSlope = 0.85f;

        [Tooltip("Slope ratio of downhill cliff drop into valley (drop / run).")]
        public float hillsideDropSlope = 0.80f;

        [Tooltip("Width of flattened roadbed under the road mesh (meters).")]
        public float roadBedFlattenWidth = 9.5f;

        [Tooltip("Maximum lateral distance to blend hillside cut into background mountain terrain (meters).")]
        public float hillsideBlendDistance = 55f;

        [Header("Phase 2: Narrow Himalayan Road & Passing Bays")]
        [Tooltip("Standard single-vehicle road width in meters (3.2 - 3.8m).")]
        public float singleLaneBaseWidth = 3.5f;

        [Tooltip("Widened width at passing bays / pull-outs in meters (5.0 - 6.0m).")]
        public float passingBayWidth = 5.5f;

        [Tooltip("Widened road width at sharp hairpin switchbacks in meters.")]
        public float hairpinWidth = 5.2f;

        [Tooltip("Interval between passing bay pull-outs along the road (meters).")]
        public float passingBayIntervalMeters = 180f;

        [Tooltip("Length of full-width passing zone at each pull-out (meters).")]
        public float passingBayLengthMeters = 28f;

        [Tooltip("Width of soft loose mud/gravel shoulder on each side of the road (meters).")]
        public float softShoulderWidthMeters = 0.85f;

        [Tooltip("PhysicMaterial dynamic/static friction on soft shoulders.")]
        public float softShoulderFriction = 0.42f;

        [Header("Phase 2: Patchy Barriers & Parapets")]
        [Tooltip("Percentage of valley cliff edge covered by steel crash barriers (~35%).")]
        [Range(10f, 80f)]
        public float barrierCoveragePercent = 35f;

        [Tooltip("Percentage of valley edge covered by vintage stone parapet masonry walls (~18%).")]
        [Range(5f, 50f)]
        public float parapetWallCoveragePercent = 18f;

        [Header("Phase 3: Cliff-Edge Physics & Fall Detection")]
        [Tooltip("Grip multiplier on soft shoulder mud/gravel (0.25 - 0.70).")]
        [Range(0.25f, 0.90f)]
        public float softShoulderGrip = 0.42f;

        [Tooltip("Rolling resistance drag force in Newtons on soft shoulder.")]
        public float softShoulderDrag = 1100f;

        [Tooltip("Downward sinking force in Newtons on soft shoulder.")]
        public float softShoulderSink = 1400f;

        [Tooltip("Vehicle roll/tilt angle (degrees) beyond which car loses balance.")]
        [Range(18f, 55f)]
        public float tiltThresholdDeg = 32f;

        [Tooltip("Duration in seconds tilt can exceed threshold before physics drops the car (0.70s).")]
        [Range(0.2f, 2.0f)]
        public float tiltTimeoutSec = 0.70f;

        [Tooltip("Vertical fall drop threshold in meters below road before respawn sequence triggers.")]
        public float fallDropThreshold = 8.0f;

        [Tooltip("Screen fade transition duration in seconds.")]
        public float screenFadeDurationSec = 0.40f;

        [Header("Phase 4: Realistic Mountain Drivetrain")]
        [Tooltip("Enable realistic 6-speed automatic gearbox, grade-aware shifting, 4WD system, and engine braking.")]
        public bool realisticDrivetrain = true;

        [Tooltip("Initial 4WD transfer case mode (2H, 4H, 4L).")]
        public HillDrive.Vehicle.DriveMode4WD default4WDMode = HillDrive.Vehicle.DriveMode4WD.FourWheelDriveHigh;

        [Tooltip("Diff-lock toggle state by default.")]
        public bool defaultDiffLock = false;

        [Tooltip("Hill descent assist (HDC) toggle state by default.")]
        public bool defaultHdc = false;

        [Tooltip("Target crawl speed in km/h when Hill Descent Control is engaged on downhill slopes.")]
        public float hdcDescentSpeedKmh = 10f;

        [Header("Surface Friction & Road Physics")]
        [Tooltip("Road width in meters across two lanes.")]
        public float roadWidthMeters = 3.5f;

        [Tooltip("Tire grip multiplier on paved mountain asphalt.")]
        public float asphaltGrip = 1.0f;

        [Tooltip("Tire grip multiplier on roadside dirt/gravel shoulders.")]
        public float gravelShoulderGrip = 0.42f;

        [Tooltip("Tire grip multiplier inside Landslide/Mudslide hazard zones.")]
        public float mudslideGrip = 0.52f;

        [Tooltip("Tire grip multiplier during waterfall stream road crossings.")]
        public float waterfallStreamGrip = 0.58f;

        [Header("Atmosphere & Himalayan Mist")]
        [Tooltip("Intensity of the direct Himalayan mountain sun.")]
        public float sunIntensity = 1.25f;

        [Tooltip("Color tint of the morning/afternoon sun.")]
        public Color sunLightColor = new Color(1.0f, 0.94f, 0.82f);

        [Tooltip("Enable atmospheric altitude mist / URP fog.")]
        public bool enableMountainMist = true;

        [Tooltip("Density of the valley depth mist.")]
        public float mistDensity = 0.0032f;

        [Tooltip("Color of the mountain gorge mist.")]
        public Color mistColor = new Color(0.68f, 0.76f, 0.84f);

        [Header("Alaknanda Glacial River Gorge")]
        [Tooltip("World Y elevation of the river surface plane.")]
        public float riverWaterHeight = 14f;

        [Tooltip("Glacial meltwater turquoise tint.")]
        public Color riverWaterColor = new Color(0.18f, 0.62f, 0.68f, 0.88f);

        [Header("Phase 5: Single-Lane Oncoming Mountain Traffic & Yielding")]
        [Tooltip("Maximum active AI vehicles pooled around player (3-5 for 30-60 FPS mobile).")]
        public int maxActiveVehicles = 4;

        [Tooltip("Probability of oncoming vehicle vs same direction (0.7 = 70% oncoming).")]
        [Range(0f, 1f)] public float oncomingTrafficProbability = 0.70f;

        [Tooltip("Pluggable rule deciding who yields at single-lane bottlenecks.")]
        public HillDrive.Gameplay.Traffic.YieldRuleType trafficYieldRule = HillDrive.Gameplay.Traffic.YieldRuleType.AiAlwaysYields;

        [Tooltip("Lateral offset to tuck into passing bay towards hillside (meters).")]
        public float passingBayTuckOffset = 1.45f;

        [Tooltip("Careful speed while reversing to passing bay (m/s).")]
        public float aiReverseSpeedMs = 2.4f;

        [Tooltip("Duration of honking warning before reversing (seconds).")]
        public float aiHonkDuration = 1.4f;

        [Tooltip("Minimum cruising speed for heavy buses/trucks (m/s).")]
        public float trafficMinSpeedMs = 5.2f;

        [Tooltip("Maximum cruising speed for cars/taxis (m/s).")]
        public float trafficMaxSpeedMs = 8.2f;

        [Header("Phase 6: River Crossing & Rough Road Sections")]
        [Tooltip("Maximum safe wading depth in meters before engine intake floods and stalls (~0.60m).")]
        [Range(0.30f, 1.20f)]
        public float maxWadeDepthMeters = 0.60f;

        [Tooltip("Duration in seconds of deep submersion (>0.60m) before engine hydro-locks.")]
        [Range(0.2f, 2.5f)]
        public float deepWaterStallDelaySec = 0.65f;

        [Tooltip("River downstream push force in Newtons on submerged vehicles.")]
        public float riverFlowPushForceN = 2200f;

        [Tooltip("Tire grip multiplier when crossing wet slippery riverbed boulders.")]
        [Range(0.2f, 0.9f)]
        public float riverbedGripMultiplier = 0.48f;

        [Tooltip("Hydrodynamic drag force per submerged wheel per m/s velocity.")]
        public float waterDragCoefficient = 480f;

        [Tooltip("Elevation of the primary waterfall stream crossing water surface plane (meters).")]
        public float waterfallCrossingWaterPlaneY = 225.25f;

        [Header("Mobile 30-60 FPS Performance Limits")]
        [Tooltip("Target display frame rate (60 for smoothness, 30 for low-end battery).")]
        public int targetFrameRate = 30; // Fix5: 30 FPS cap, QualityPreset ke saath

        [Tooltip("Real-time shadow distance in meters.")]
        public float shadowDistance = 55f;

        [Tooltip("Combine static crash barriers and retaining walls into single batched submeshes.")]
        public bool batchStaticProps = true;

        [Tooltip("Distance at which pine trees transition to lowest billboard LOD (meters).")]
        public float treeCullDistance = 180f;

        private void Start()
        {
            Application.targetFrameRate = targetFrameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            RenderSettings.fog = enableMountainMist;
            if (enableMountainMist)
            {
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = mistDensity;
                RenderSettings.fogColor = mistColor;
            }
        }
    }
}
