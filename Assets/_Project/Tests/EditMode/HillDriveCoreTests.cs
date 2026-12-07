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
    }
}
