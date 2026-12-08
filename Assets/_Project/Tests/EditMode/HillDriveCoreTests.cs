using NUnit.Framework;
using UnityEngine;

namespace HillDrive.Tests
{
    public class HillDriveCoreTests
    {
        [Test]
        public void AllCarSpecs_HaveSufficientFuelAndValidGears()
        {
            var specs = Resources.LoadAll<ScriptableObject>("CarSpecs");
            Assert.GreaterOrEqual(specs.Length, 15, "Expected at least 15 CarSpecSO assets in Resources/CarSpecs");

            foreach (var obj in specs)
            {
                var t = obj.GetType();
                float fuelDur = (float)t.GetField("fullTankDurationSeconds").GetValue(obj);
                float mass = (float)t.GetField("massKg").GetValue(obj);
                float[] gears = (float[])t.GetField("gearRatios").GetValue(obj);

                Assert.GreaterOrEqual(fuelDur, 1500f, $"{obj.name} fuel duration too short: {fuelDur}");
                Assert.Greater(mass, 500f, $"{obj.name} massKg invalid: {mass}");
                Assert.IsNotNull(gears, $"{obj.name} gearRatios null");
                Assert.GreaterOrEqual(gears.Length, 4, $"{obj.name} needs >= 4 gears");
            }
        }

        [Test]
        public void AllVehiclePrefabs_HavePhysicsAndControllers()
        {
            var prefabs = Resources.LoadAll<GameObject>("Vehicles");
            Assert.GreaterOrEqual(prefabs.Length, 13, "Expected >= 13 vehicle prefabs in Resources/Vehicles");

            foreach (var p in prefabs)
            {
                Assert.IsNotNull(p.GetComponent<Rigidbody>(), $"{p.name} missing Rigidbody");
                Assert.GreaterOrEqual(p.GetComponentsInChildren<WheelCollider>(true).Length, 4, $"{p.name} needs 4 WheelColliders");
            }
        }

        [Test]
        public void AllMissions_ExistInResources()
        {
            var missions = Resources.LoadAll<ScriptableObject>("Missions");
            Assert.GreaterOrEqual(missions.Length, 6, "Expected >= 6 MissionConfigSO assets in Resources/Missions (PROG-001)");
        }

        [Test]
        public void AllAudioConfigs_DoNotUseImpactThudForGearShift()
        {
            var configs = Resources.LoadAll<ScriptableObject>("AudioConfigs");
            Assert.GreaterOrEqual(configs.Length, 13, "Expected >= 13 VehicleAudioConfigSO assets");
            foreach (var cfg in configs)
            {
                var field = cfg.GetType().GetField("gearShiftClip");
                var clip = field != null ? field.GetValue(cfg) as AudioClip : null;
                if (clip != null)
                    Assert.IsFalse(clip.name.Contains("Impact"), $"{cfg.name} still uses harsh Impact clip for gearShiftClip (AUD-003)");
            }
        }

        [Test]
        public void AllVehiclePrefabs_HaveNoPlayOnAwakeAudioSources()
        {
            var prefabs = Resources.LoadAll<GameObject>("Vehicles");
            foreach (var p in prefabs)
            {
                foreach (var src in p.GetComponentsInChildren<AudioSource>(true))
                {
                    Assert.IsFalse(src.playOnAwake, $"{p.name}/{src.name} has playOnAwake=true (AUD-002)");
                }
            }
        }

        [Test]
        public void All5TrafficConfigs_ExistInResources()
        {
            var configs = Resources.LoadAll<ScriptableObject>("TrafficConfigs");
            Assert.GreaterOrEqual(configs.Length, 5, "Expected 5 MapTrafficConfigSO assets in Resources/TrafficConfigs (TRA-001)");
        }
    }
}
