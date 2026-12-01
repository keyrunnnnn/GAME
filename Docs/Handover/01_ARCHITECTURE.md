# 01. Architecture & Script Inventory

## 1. Script Inventory by System

### Core (`Assets/_Project/Scripts/Core/`)
- `LocalizationManager.cs`: Static EN/HI string table (`23` keys) persisted in `PlayerPrefs` (`HillDrive_Language`) with `OnLanguageChanged` event.

### Vehicle (`Assets/_Project/Scripts/Vehicle/`)
- `CarController.cs`: Core `Rigidbody` + 4x `WheelCollider` vehicle physics, 6-speed gearbox, RPM, torque curve, AWD/4WD/RWD, anti-roll bars, downforce, reset.
- `CarSpecSO.cs`: `ScriptableObject` holding per-vehicle physics, thermal, hill-start, tyre, fuel, cockpit, and audio parameters.
- `CarEvents.cs`: Static C# event bus (`OnBrakeTemperatureChanged`, `OnEngineTemperatureChanged`, `OnChockPlaced`, `OnTyrePressureChanged`, `OnChainsStateChanged`, `OnTyrePunctured`, `OnVehicleBreakdown`, etc.).
- `VehicleCatalog.cs`: Static catalog of 15 playable vehicles (`VehicleSpec[]`) + `LoadCarSpec(carId)` (`AssetDatabase` in Editor, runtime fallback needed for builds — see Section 9).
- `VehicleThermalSystem.cs`: Per-wheel brake heating/cooling + fade curve (`brakeFadeMinMultiplier = 0.40`), engine heat/coolant/airflow model, overheat shutdown, and lower-gear hint.
- `HillStartAndChockSystem.cs`: Slope hill-start brake hold (`1.5s`) and physical stone wheel chock (`Pathar`) placement/removal.
- `TyreAndSurfaceSystem.cs`: Front/rear tyre PSI (`15–40 PSI`), snow chains, 8-surface classification (`HimalayanSurface`), and per-wheel `WheelFrictionCurve` modification.
- `SurfaceDetector.cs`: Spline-based lateral edge detection, soft-shoulder drag, 65% sloped shoulder vs 35% sheer vertical cut fall physics, and auto-respawn.
- `FuelSystem.cs`: RPM + 4L-load fuel drain (`fullTankDurationSeconds`), empty-tank engine cutoff, and `Refuel()`.
- `WaterWadingHandler.cs`: Wheel submersion depth calculation, hydrodynamic drag, river flow push, splash particles, and hydro-lock engine stall above `0.60m`.
- `CarCustomizationApplier.cs`: Applies saved paint color (`MaterialPropertyBlock`) and drive mode from `PlayerPrefs`.
- `CarEffectsController.cs`: Engine pitch/volume, ignition crank SFX, skid/gravel loops, horn (`OnPlayerHornHonked`), and tyre smoke/dust particles.
- `CarLightsController.cs`: Headlight toggle, brake lights, and reverse lights.
- `CockpitDashboardAnimator.cs`: Animates interior steering wheel and speedometer needle in FPV/cockpit view.

### Gameplay & Traffic (`Assets/_Project/Scripts/Gameplay/`)
- `PlayerVehicleSpawner.cs` (`[DefaultExecutionOrder(-200)]`): Sets `Application.targetFrameRate = 60`, spawns selected vehicle from `Resources/Vehicles/`, binds `CameraManager`, `CarInputProvider`, `DriveHudController`, `RouteProgressManager`, `WeatherAndAtmosphereController`, `SurfaceDetector`, `VehicleSetupPanel`, `DebugPanel`.
- `RouteProgressManager.cs`: Tracks distance `s` along `RoadSpline`, checkpoints/respawn, climb timer, and `PlayerPrefs` best climb times.
- `RoadHazardZone.cs`: Trigger zones for mud, landslide rocks, and broken road patches modifying grip/drag.
- `FuelPickup.cs`: Collectible jerrycan trigger restoring fuel.
- `OncomingTrafficCar.cs`: Legacy simple oncoming spline car (used only on `HillDrive` / `HaldwaniNainital`).
- `Traffic/RoadData.cs` **(New R1)**: Authoritative spline `s` evaluator, hill-side detector, 57 auto-generated `RoadPassingBay` entries with 5-point tuck paths, and Scene gizmos.
- `Traffic/KinematicTrafficAgent.cs` **(New R2)**: Kinematic `Rigidbody.MovePosition`/`MoveRotation` spline follower with curvature speed control, surface raycast snap, and fake suspension.
- `Traffic/PassingBayRegistry.cs`: Legacy bay registry (used by `SingleLaneTrafficCar`).
- `Traffic/SingleLaneTrafficManager.cs` & `SingleLaneTrafficCar.cs` & `IYieldDecisionPolicy.cs` & `OverheadTrafficBillboard.cs`: Legacy Phase 5 traffic system (being replaced by R1–R5).

### Camera, Input, Environment, UI
- `Camera/CameraManager.cs`, `ChaseCameraController.cs`, `FixedAnchorCameraRig.cs`, `TouchOrbitZone.cs`: Multi-rig camera switcher (Chase, Hood, Cockpit/FPV) with touch orbit and terrain collision.
- `Input/CarInputProvider.cs`: Multi-touch pedals (`Gas`, `Brake`, `Reverse`), `TouchSteeringWheel`, `Tilt` (accelerometer), `Buttons` steering, and Editor keyboard overlay.
- `Environment/UttarakhandRouteConfig.cs`, `WeatherAndAtmosphereController.cs`, `HimalayanAmbienceController.cs`, `QualityPresetController.cs`, `WaterCrossingVolume.cs`, `RiverWaterFlowAnimator.cs`, `RoadsideLivestock.cs`.
- `UI/MainMenuController.cs`, `DriveHudController.cs`, `VehicleSetupPanel.cs`, `DebugPanel.cs`, `CliffEdgeHudUI.cs`, `HoldButton.cs`, `TouchSteeringWheel.cs`.
- `Editor/` (16 scripts): Procedural scene/map/prefab/UI builders (`UttarakhandRouteGenerator`, `VehicleCatalogBuilder`, `TrafficPrefabsBuilder`, `CarAndUiBuilder`, `MenuOptimizationUtility`, `CarSpecFactory`, etc.).

## 2. Communication & Initialization Order
1. `PlayerVehicleSpawner.Awake()` (`[DefaultExecutionOrder(-200)]`) runs first in gameplay scenes, instantiates the chosen `Resources/Vehicles/<Id>.prefab`, and calls `BindTarget(...)` / `BindCar(...)` on scene managers.
2. **Runtime Communication:**
   - Static C# event bus `CarEvents` decouples `VehicleThermalSystem`, `HillStartAndChockSystem`, and `TyreAndSurfaceSystem` from `DriveHudController` and `VehicleSetupPanel`.
   - `LocalizationManager.OnLanguageChanged` notifies `VehicleSetupPanel` and `DebugPanel`.
   - `CarEffectsController.OnPlayerHornHonked` notifies nearby AI traffic.

## 3. Object Hierarchies

### Gameplay Car Hierarchy (`Resources/Vehicles/<Id>.prefab`)
```text
<CarId> [Tag: Player] (Rigidbody, BoxCollider minY=+0.42m, CarController, CarLightsController, CarEffectsController, FuelSystem, CarCustomizationApplier, SurfaceDetector, VehicleThermalSystem, HillStartAndChockSystem, TyreAndSurfaceSystem)
├── VisualModel (or Model_ReplaceableHere/Thar_Body on TharCar)
├── WheelVisuals (enabled on TharCar; disabled on FBX cars with built-in wheels)
├── WheelColliders (WC_FL, WC_FR, WC_RL, WC_RR)
├── CockpitInterior (DashboardCowl, CockpitSteeringWheel, SpeedDialFace, Needle)
├── HeadlightBeams (Headlight_L, Headlight_R)
├── Audio_Engine, Audio_Skid, Audio_Dirt, Audio_Horn, Audio_Impact
└── FX_TireSmoke, FX_DirtDust
```

### Gameplay Scene Hierarchy (`UttarakhandRoute.unity`)
```text
UttarakhandRoute
├── Main Camera (Camera, AudioListener, CameraManager, ChaseCameraController, FixedAnchorCameraRig[Hood], FixedAnchorCameraRig[Cockpit])
├── Directional Light
├── HimalayanTerrain (Terrain, TerrainCollider)
├── MountainRoadRoot (RoadSpline, MountainRoadMesh, MountainRoad_SoftShoulders, MountainRoad_SheerCurbs, CrashBarriers, RiverCrossing_WaterfallGorge, RiverbedWash_Valley1, Uttarakhand_BrokenRoadSections)
├── GameSystems (PlayerVehicleSpawner, RouteProgressManager, WeatherAndAtmosphereController, QualityPresetController, HimalayanAmbienceController, RoadData, SingleLaneTrafficManager)
├── HillDriveCanvas (DriveHudController, CliffEdgeHudUI, VehicleSetupPanel, SteeringSideRoot, PedalsSideRoot, TopBar, Telemetry)
├── CarInputController (CarInputProvider)
└── DebugPanel (DebugPanel - OnGUI)
```

### Main Menu Scene Hierarchy (`MainMenu.unity`)
```text
MainMenu
├── Main Camera (Camera, AudioListener)
├── Directional Light (shadows=None)
├── TharTurntable (MenuBlobShadow + dynamically loaded active Showcase_<Id>)
├── MainMenuStaticCanvas (Canvas: TitleText, SubtitleText)
├── MainMenuCanvas (Canvas, MainMenuController: VehicleSwitcher, FloatingMenu, RouteSelectionDrawer, SettingsDrawer)
└── EventSystem (InputSystemUIInputModule)
```

## 4. Design Patterns & Coupling Notes
- **Patterns:** Static Event Bus (`CarEvents`, `LocalizationManager`), Strategy (`IYieldDecisionPolicy`), Adapter/Rig (`ICarCameraRig`), Data-Driven SO (`CarSpecSO`), LRU Cache (`MainMenuController`), Object Pool (`SingleLaneTrafficManager`).
- **Coupling Issues:** Heavy reliance on `FindAnyObjectByType<T>()` during `Awake()`/`Start()` (50+ call sites across runtime/editor scripts, though none in `Update()`). `VehicleCatalog.LoadCarSpec()` uses `#if UNITY_EDITOR AssetDatabase.LoadAssetAtPath` and needs `CarSpecSO` assets moved into `Resources/` for Android runtime loading (currently returns `null` in APK builds).
