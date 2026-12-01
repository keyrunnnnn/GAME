# Key Numeric Tunables & Constants

| Category | Parameter / Constant | Current Value | File / Location |
| :--- | :--- | :--- | :--- |
| **Physics / Time** | `Fixed Timestep` | `0.02` s (`50 Hz`) | `ProjectSettings/TimeManager.asset` |
| **Physics / Time** | `Maximum Allowed Timestep` | `0.33333334` s | `ProjectSettings/TimeManager.asset` |
| **Physics / World** | `Gravity` | `(0, -9.81, 0)` m/s^2 | `ProjectSettings/DynamicsManager.asset` |
| **Physics / World** | `DefaultContactOffset` | `0.01` m | `ProjectSettings/DynamicsManager.asset` |
| **Drivetrain** | 6-Speed Gear Ratios | `{4.15, 2.75, 1.85, 1.35, 1.00, 0.78}` | `CarController.cs` |
| **Drivetrain** | `finalDriveRatio` | `3.85` | `CarController.cs` |
| **Drivetrain** | AWD Torque Split | `45%` Front / `55%` Rear | `CarController.cs` |
| **Brakes & Aero** | `maxBrakeTorque` | `3800` Nm | `CarController.cs` |
| **Brakes & Aero** | `handbrakeTorque` | `4500` Nm | `CarController.cs` |
| **Suspension** | `antiRollStiffness` | `6500` (Front) / `5500` (Rear) | `CarController.cs` |
| **Aero** | `downforceFactor` | `35` | `CarController.cs` |
| **Clearance** | `BoxCollider` `minY` | `+0.42` m | `CarController.cs` |
| **Traffic (Legacy)** | `maxActiveVehicles` | `8` (70% oncoming / 30% same-dir) | `SingleLaneTrafficManager.cs` |
| **Traffic (Legacy)** | `defaultCruiseSpeedMs` | `7.5` m/s (`~27 km/h`) | `SingleLaneTrafficManager.cs` / `SingleLaneTrafficCar.cs` |
| **Traffic (Legacy)** | `reverseSpeedMs` | `2.4` m/s (`~8.6 km/h`) | `SingleLaneTrafficCar.cs` |
| **Traffic (Legacy)** | `detectionDistance` / `stopDistanceBuffer` | `15.0` m / `9.0` m | `SingleLaneTrafficCar.cs` |
| **Traffic (Legacy)** | `passingBayTuckOffset` | `1.45` m | `SingleLaneTrafficCar.cs` |
| **Traffic (Legacy)** | `WaitingInBay` anti-deadlock timeout | `5.5` s | `SingleLaneTrafficCar.cs` |
| **Traffic (New R1)** | `UttarakhandRoute` Spline Length | `7,404` m | `RoadData.cs` |
| **Traffic (New R1)** | Passing Bay Count & Spacing | `57` bays (`91.7 m – 165.7 m`) | `RoadData.cs` |
| **Livestock** | `approachDetectRadius` / `hornDetectRadius` | `22` m / `45` m | `RoadsideLivestock.cs` |
| **Livestock** | `patienceWaitDelay` / `trotSpeed` | `3.2` s / `2.6` m/s | `RoadsideLivestock.cs` |
| **Input** | `TouchSteeringWheel` `maxWheelAngle` | `220` deg | `TouchSteeringWheel.cs` |
| **Input** | `TouchSteeringWheel` `responseExponent` | `1.55` | `TouchSteeringWheel.cs` |
| **Input** | `tiltSensitivity` / `tiltDeadzone` | `1.45` / `0.06` | `CarInputProvider.cs` |
| **Camera (FPV/Hood)** | `baseFov` / `maxFov` | `65` / `78` deg (at `100 km/h`) | `FixedAnchorCameraRig.cs` |
| **Audio** | `minEnginePitch` / `maxEnginePitch` | `0.72` / `2.05` | `CarEffectsController.cs` |
| **Audio** | `minImpactSpeed` / `impactCooldown` | `3.5` m/s / `0.35` s | `CarEffectsController.cs` |
| **Main Menu Perf** | `maxPooledPreviews` / `mobileMenuRenderScale` | `4` / `0.80` | `MainMenuController.cs` |
| **Main Menu Perf** | `MenuAwake` (Before -> After) | `748.45 ms` -> `157.53 ms` | Measured Play Mode logs |
| **Main Menu Perf** | Pooled Car Switch (Before -> After) | `547–930 ms` -> `0.12 ms` (`0 KB` GC) | Measured Play Mode logs |
| **Quality Presets** | `BatterySaver30` / `Balanced60` Render Scale | `0.80` (`30 FPS`) / `0.90` (`60 FPS`) | `QualityPresetController.cs` |
| **Build / APK** | `HillDrive_Uttarakhand.apk` Size | `291,857,470` bytes (`~278 MB`) | `Builds/Android/HillDrive_Uttarakhand.apk` |
| **Build / Content** | `ContentSizeSummary.txt` Total / Mesh | `482.2 mb` / `343.0 mb` | `Library/BuildHistory/.../ContentSizeSummary.txt` |
| **Vehicle Specs** | `CarSpecSO` Count & Validation | `15/15` in `Assets/Resources/CarSpecs/` | `VehicleCatalog.cs` / `CarSpecValidator.cs` |
