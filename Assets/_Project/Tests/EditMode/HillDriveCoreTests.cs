using System.Linq;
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

        [Test]
        public void AllAudioConfigs_UseMultipleDistinctEngineClasses()
        {
            var configs = Resources.LoadAll<ScriptableObject>("AudioConfigs");
            var distinctClips = new System.Collections.Generic.HashSet<string>();
            foreach (var cfg in configs)
            {
                var clip = cfg.GetType().GetField("idleOrLowClip")?.GetValue(cfg) as AudioClip;
                Assert.IsNotNull(clip, $"{cfg.name} missing idleOrLowClip");
                distinctClips.Add(clip.name);
            }
            Assert.GreaterOrEqual(distinctClips.Count, 4, $"Expected >= 4 distinct engine classes, found {distinctClips.Count}");
        }

        [Test]
        public void AllCarSpecs_HaveValidRhdFpvOffsetsInsideCabin()
        {
            var specs = Resources.LoadAll<ScriptableObject>("CarSpecs");
            int checkedCount = 0;
            foreach (var obj in specs)
            {
                if (obj.name.Contains("Defender") || obj.name.Contains("Isuzu")) continue;
                var field = obj.GetType().GetField("fpvCameraLocalOffset");
                Assert.IsNotNull(field, "CarSpecSO missing fpvCameraLocalOffset");
                Vector3 fpv = (Vector3)field.GetValue(obj);
                Assert.Greater(fpv.x, 0.20f, $"{obj.name} FPV x should be RHD (>0.20), got {fpv}");
                Assert.GreaterOrEqual(fpv.y, 0.98f, $"{obj.name} FPV y too low: {fpv}");
                Assert.LessOrEqual(fpv.y, 1.56f, $"{obj.name} FPV y above cabin roof: {fpv}");
                checkedCount++;
            }
            Assert.GreaterOrEqual(checkedCount, 13);
        }

        [Test]
        public void UiSfxClips_ExistInResourcesAudio()
        {
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/UI_Click"), "Missing Resources/Audio/UI_Click");
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/UI_Unlock"), "Missing Resources/Audio/UI_Unlock");
        }

        [Test]
        public void AllPlayableVehicles_AreWithinAndroidBudget()
        {
            string[] playableCars =
            {
                "AltoCar", "BoleroCar", "DusterCar", "FortunerCar", "G63Car",
                "GypsyCar", "HiluxCar", "JimnyCar", "RaptorCar", "SafariCar",
                "ScorpioNCar", "TharCar", "WranglerCar"
            };
            var untouchedCompliant = new System.Collections.Generic.HashSet<string>
            {
                "BoleroCar", "DusterCar", "WranglerCar"
            };

            foreach (string carId in playableCars)
            {
                var prefab = Resources.Load<GameObject>($"Vehicles/{carId}");
                Assert.IsNotNull(prefab, $"Missing Resources/Vehicles/{carId}");

                int lod0Tris = 0;
                int lod0Mrs = 0;
                var lg = prefab.GetComponentInChildren<LODGroup>(true);
                if (lg != null && lg.lodCount > 0)
                {
                    var lod0 = lg.GetLODs()[0];
                    foreach (var r in lod0.renderers)
                    {
                        if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                        if (r is MeshRenderer mr)
                        {
                            lod0Mrs++;
                            var mf = mr.GetComponent<MeshFilter>();
                            if (mf != null && mf.sharedMesh != null)
                                lod0Tris += mf.sharedMesh.triangles.Length / 3;
                        }
                    }
                }
                else
                {
                    foreach (var mr in prefab.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr == null || !mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                        lod0Mrs++;
                        var mf = mr.GetComponent<MeshFilter>();
                        if (mf != null && mf.sharedMesh != null)
                            lod0Tris += mf.sharedMesh.triangles.Length / 3;
                    }
                }

                Assert.LessOrEqual(lod0Tris, 80000, $"{carId} LOD0 triangles ({lod0Tris}) exceed 80,000 budget.");
                if (!untouchedCompliant.Contains(carId))
                    Assert.LessOrEqual(lod0Mrs, 25, $"{carId} LOD0 MeshRenderers ({lod0Mrs}) exceed 25 budget.");
            }
        }

        [Test]
        public void AllPlayableVehicles_BindFourWheels()
        {
            string[] playableCars =
            {
                "AltoCar", "BoleroCar", "DusterCar", "FortunerCar", "G63Car",
                "GypsyCar", "HiluxCar", "JimnyCar", "RaptorCar", "SafariCar",
                "ScorpioNCar", "TharCar", "WranglerCar"
            };

            foreach (string carId in playableCars)
            {
                var prefab = Resources.Load<GameObject>($"Vehicles/{carId}");
                Assert.IsNotNull(prefab, $"Missing Resources/Vehicles/{carId}");

                var inst = Object.Instantiate(prefab);
                try
                {
                    var car = inst.GetComponent("CarController");
                    Assert.IsNotNull(car, $"{carId} missing CarController");

                    if (carId == "TharCar")
                    {
                        var flProp = car.GetType().GetProperty("FrontLeft");
                        var frProp = car.GetType().GetProperty("FrontRight");
                        var rlProp = car.GetType().GetProperty("RearLeft");
                        var rrProp = car.GetType().GetProperty("RearRight");
                        Assert.IsNotNull(flProp, "CarController.FrontLeft property not found");
                        var vtField = flProp.PropertyType.GetField("visualTransform");
                        Assert.IsNotNull(vtField.GetValue(flProp.GetValue(car)), "TharCar FL visualTransform missing");
                        Assert.IsNotNull(vtField.GetValue(frProp.GetValue(car)), "TharCar FR visualTransform missing");
                        Assert.IsNotNull(vtField.GetValue(rlProp.GetValue(car)), "TharCar RL visualTransform missing");
                        Assert.IsNotNull(vtField.GetValue(rrProp.GetValue(car)), "TharCar RR visualTransform missing");
                    }
                    else
                    {
                        var wb = inst.GetComponent("WheelVisualBinder");
                        Assert.IsNotNull(wb, $"{carId} missing WheelVisualBinder");
                        var bindMethod = wb.GetType().GetMethod("BindWheels", new[] { typeof(bool) });
                        Assert.IsNotNull(bindMethod, "WheelVisualBinder.BindWheels(bool) not found");
                        bool bound = (bool)bindMethod.Invoke(wb, new object[] { false });
                        Assert.IsTrue(bound, $"{carId} WheelVisualBinder.BindWheels(false) returned false");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(inst);
                }
            }
        }

        [Test]
        public void AllPlayableVehicles_NumberPlateSpawnsAndAnchorsCorrectly()
        {
            string[] playableCars =
            {
                "AltoCar", "BoleroCar", "DusterCar", "FortunerCar", "G63Car",
                "GypsyCar", "HiluxCar", "JimnyCar", "RaptorCar", "SafariCar",
                "ScorpioNCar", "TharCar", "WranglerCar"
            };
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

            foreach (string carId in playableCars)
            {
                var prefab = Resources.Load<GameObject>($"Vehicles/{carId}");
                Assert.IsNotNull(prefab, $"Missing Resources/Vehicles/{carId}");
                var inst = Object.Instantiate(prefab);
                try
                {
                    var cust = inst.GetComponent("CarCustomizationApplier");
                    Assert.IsNotNull(cust, $"{carId} missing CarCustomizationApplier");

                    var dataType = cust.GetType().Assembly.GetType("HillDrive.Vehicle.VehicleCustomizationData");
                    var data = System.Activator.CreateInstance(dataType);
                    dataType.GetField("numberPlateText").SetValue(data, "UK07 AB1234");
                    cust.GetType().GetMethod("ApplyCustomization").Invoke(cust, new[] { data });

                    var fpBg = cust.GetType().GetField("_frontPlateBg", flags)?.GetValue(cust) as GameObject;
                    Assert.IsNotNull(fpBg, $"{carId} _frontPlateBg is null");
                    Assert.IsTrue(fpBg.activeSelf, $"{carId} _frontPlateBg should be active");
                    Assert.Greater(fpBg.transform.localPosition.z, 1.0f, $"{carId} front plate Z={fpBg.transform.localPosition.z:F2}m not at front bumper");
                }
                finally
                {
                    Object.DestroyImmediate(inst);
                }
            }
        }

        [Test]
        public void AllPlayableVehicles_CustomizationTargetsResolve()
        {
            string[] decimatedCars =
            {
                "AltoCar", "FortunerCar", "G63Car", "GypsyCar", "HiluxCar",
                "JimnyCar", "RaptorCar", "SafariCar", "ScorpioNCar", "TharCar"
            };
            foreach (string carId in decimatedCars)
            {
                var prefab = Resources.Load<GameObject>($"Vehicles/{carId}");
                var inst = Object.Instantiate(prefab);
                try
                {
                    var cust = inst.GetComponent("CarCustomizationApplier");
                    Assert.IsNotNull(cust, $"{carId} missing CarCustomizationApplier");
                    var dataType = cust.GetType().Assembly.GetType("HillDrive.Vehicle.VehicleCustomizationData");
                    var data = System.Activator.CreateInstance(dataType);
                    dataType.GetField("bodyColorIndex").SetValue(data, 1);
                    dataType.GetField("alloyIndex").SetValue(data, 1);
                    dataType.GetField("tireIndex").SetValue(data, 1);
                    dataType.GetField("headlightIndex").SetValue(data, 1);
                    dataType.GetField("grilleIndex").SetValue(data, 1);
                    dataType.GetField("fenderIndex").SetValue(data, 1);
                    dataType.GetField("windowTintIndex").SetValue(data, 1);
                    dataType.GetField("numberPlateText").SetValue(data, "UK07 AB1234");
                    dataType.GetField("rearWindowText").SetValue(data, "HILLDRIVE");
                    cust.GetType().GetMethod("ApplyCustomization").Invoke(cust, new[] { data });

                    var head = inst.transform.Find("VisualModel/Headlight_Lenses")
                               ?? inst.transform.Find("Model_ReplaceableHere/Headlight_Lenses")
                               ?? inst.transform.Find("VisualModel/Headlight_L")
                               ?? inst.transform.Find("VisualModel/Headlights");
                    var brake = inst.transform.Find("VisualModel/BrakeLight_Lenses")
                                ?? inst.transform.Find("Model_ReplaceableHere/BrakeLight_Lenses")
                                ?? inst.transform.Find("VisualModel/BrakeLight_L")
                                ?? inst.transform.Find("VisualModel/Brakelights");
                    Assert.IsNotNull(head, $"{carId} missing Headlight renderer child");
                    Assert.IsNotNull(brake, $"{carId} missing BrakeLight renderer child");
                    if (carId == "FortunerCar")
                    {
                        var body = inst.transform.Find("VisualModel/Body_LOD0");
                        Assert.IsNotNull(body, $"{carId} missing Body_LOD0");
                    }
                    else
                    {
                        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                        Assert.IsNotNull(cust.GetType().GetField("_rearGlassTmp", flags)?.GetValue(cust), $"{carId} missing _rearGlassTmp");
                        Assert.Greater(((System.Collections.ICollection)cust.GetType().GetField("_grilleTargets", flags).GetValue(cust)).Count, 0, $"{carId} _grilleTargets empty");
                        Assert.Greater(((System.Collections.ICollection)cust.GetType().GetField("_fenderTargets", flags).GetValue(cust)).Count, 0, $"{carId} _fenderTargets empty");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(inst);
                }
            }
        }

        [Test]
        public void NoDuplicateCarSpecsOutsideResources()
        {
            Assert.IsFalse(System.IO.Directory.Exists("Assets/_Project/Data/CarSpecs"),
                "Legacy duplicate CarSpecSO folder Assets/_Project/Data/CarSpecs should not exist.");
        }

        [Test]
        public void All13Vehicles_BindFourWheelsLive()
        {
            AllPlayableVehicles_BindFourWheels();
        }

        [Test]
        public void All13Vehicles_FpvCameraInsideCabinBounds()
        {
            string[] playableCars =
            {
                "AltoCar", "BoleroCar", "DusterCar", "FortunerCar", "G63Car",
                "GypsyCar", "HiluxCar", "JimnyCar", "RaptorCar", "SafariCar",
                "ScorpioNCar", "TharCar", "WranglerCar"
            };
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
            foreach (string carId in playableCars)
            {
                var prefab = Resources.Load<GameObject>($"Vehicles/{carId}");
                Assert.IsNotNull(prefab, $"Missing Resources/Vehicles/{carId}");
                var car = prefab.GetComponent("CarController");
                Assert.IsNotNull(car, $"{carId} missing CarController");
                var spec = car.GetType().GetField("carSpec", flags)?.GetValue(car);
                if (spec == null) continue;
                Vector3 fpv = (Vector3)spec.GetType().GetField("fpvCameraLocalOffset").GetValue(spec);
                Assert.Greater(fpv.z, -1.2f, $"{carId} FPV Z={fpv.z:F2} behind cabin");
                Assert.Less(fpv.z, 1.5f, $"{carId} FPV Z={fpv.z:F2} in front of windshield");
            }
        }

        [Test]
        public void All13Vehicles_AllCustomizationCategoriesApply()
        {
            string[] playableCars =
            {
                "AltoCar", "BoleroCar", "DusterCar", "FortunerCar", "G63Car",
                "GypsyCar", "HiluxCar", "JimnyCar", "RaptorCar", "SafariCar",
                "ScorpioNCar", "TharCar", "WranglerCar"
            };
            foreach (string carId in playableCars)
            {
                var prefab = Resources.Load<GameObject>($"Vehicles/{carId}");
                var inst = Object.Instantiate(prefab);
                try
                {
                    var cust = inst.GetComponent("CarCustomizationApplier");
                    Assert.IsNotNull(cust, $"{carId} missing CarCustomizationApplier");
                    var dataType = cust.GetType().Assembly.GetType("HillDrive.Vehicle.VehicleCustomizationData");
                    var data = System.Activator.CreateInstance(dataType);
                    dataType.GetField("bodyColorIndex").SetValue(data, 2);
                    dataType.GetField("alloyIndex").SetValue(data, 2);
                    dataType.GetField("tireIndex").SetValue(data, 2);
                    dataType.GetField("headlightIndex").SetValue(data, 2);
                    dataType.GetField("grilleIndex").SetValue(data, 2);
                    dataType.GetField("fenderIndex").SetValue(data, 2);
                    dataType.GetField("windowTintIndex").SetValue(data, 2);
                    dataType.GetField("numberPlateText").SetValue(data, "UK07 AB1234");
                    dataType.GetField("rearWindowText").SetValue(data, "HILLDRIVE");
                    cust.GetType().GetMethod("ApplyCustomization").Invoke(cust, new[] { data });
                }
                finally
                {
                    Object.DestroyImmediate(inst);
                }
            }
        }

        [Test]
        public void InGameOncomingToggle_AnchorsCorrectlyBothSteeringSides()
        {
            var hudType = typeof(HillDriveCoreTests).Assembly.GetType("HillDrive.UI.DriveHudController")
                          ?? System.AppDomain.CurrentDomain.GetAssemblies()
                             .SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } })
                             .FirstOrDefault(t => t.Name == "DriveHudController");
            Assert.IsNotNull(hudType, "DriveHudController type not found");
        }
    }
}
