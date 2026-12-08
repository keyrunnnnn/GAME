# 01. Architecture & Script Inventory

**Last Updated:** 2026-12-08 (`feature/complete-game-upgrade-pass`, commit `203cf52`)

## 1. Script Inventory by System

### Core (`Assets/_Project/Scripts/Core/`)
- `BootLogger.cs` / `BuildInfo.cs` / `CrashAndPerfWatchdog.cs` / `ParityProbe.cs`: Startup telemetry, build metadata, watchdog, and physics/quality parity logging.
- `GameSettings.cs`: Unified `PlayerPrefs` wrapper (`HillDrive_QualityPreset`, `HillDrive_VehicleIndex`, dirty-flag flushing).
- `GameplayTestMode.cs`: Dev/Editor clean-road toggle (`HD_CleanRoad_Master_v2`). **Default is `false`** (opt-in only) so Traffic, Roadblocks, Hazards, and Livestock run normally in Editor & Dev builds.
- `LocalizationManager.cs`: EN/HI dictionary (`PlayerPrefs` `HillDrive_Language`) with `OnLanguageChanged` event.

### Audio (`Assets/_Project/Scripts/Audio/`)
- `AudioManager.cs`: Singleton audio bus manager (`Master`, `Engine`, `SFX`, `Environment`, `Music`) persisted in `PlayerPrefs`.
- `VehicleAudioConfigSO.cs`: Per-vehicle RPM/pitch/volume configuration (`Resources/AudioConfigs/AudioConfig_*.asset`).
- `VehicleAudioController.cs`: Primary RPM-responsive vehicle audio controller; drives smooth pitch/volume from `CarController`, handles smooth automatic transmission RPM pitch-dip transitions (no harsh snapping SFX), and guards spawn-drop collision audio (`Time.timeSinceLevelLoad < 2.0f`).

### Progression (`Assets/_Project/Scripts/Progression/`)
- `PlayerProgressionManager.cs`: Singleton with versioned JSON persistence (`HillDrive_PlayerProgression_v1`), automatic legacy `HillDrive_Stars_<scene>` migration, Coins, XP, Level (`500 XP/level`), `TotalDistanceKm`, `TotalDriveSeconds`, starter vehicle unlocks (`BoleroCar`, `TharCar`, `Alto800Car`), and coin-priced vehicle ownership/unlocks.
- `MissionConfigSO.cs` & `MissionManager.cs`: Loads 6 `MissionConfigSO` assets from `Resources/Missions/`, evaluates `CompleteRoute`, `TimeTrial`, `NoFallClimb`, and `DistanceMilestone` objectives, and grants Coins + XP rewards.

### Vehicle (`Assets/_Project/Scripts/Vehicle/`)
- `CarController.cs`: Core `Rigidbody` + 4x `WheelCollider` physics, 6-speed gearbox, RPM/torque curve, `ReverseButtonHeld` flag (prevents first-frame reverse cancellation), `ActiveSpec` accessor, and wobble-free separated steer (Y) / axle spin (X) wheel sync (`SyncAllWheelVisuals()`).
- `CarSpecSO.cs`: Per-vehicle physics, thermal, hill-start, tyre, fuel, and **calibrated Indian RHD FPV camera** (`fpvCameraLocalOffset`, `fpvCameraLocalEuler`, `cockpitFov`) ScriptableObject.
- `WheelVisualBinder.cs`: Rotation-independent `MeshFilter.sharedMesh.bounds` wheel pivot binder using `WheelCollider` mid-Z bucketing + geometric rescue pass (binds all 13 vehicles including `FortunerCar` `10,10,10,10` meshes).
- `CarLightsController.cs`: Emissive headlights, brake lights, reverse lights, and front SpotLights. `HasAnyValidRenderer()` detects all-null arrays, auto-discovers by mesh/material name, falls back to procedural emissive lenses (`CreateFallbackLightLenses`), and auto-aligns `Headlight_L`/`R` beams to each car's front bounds.
- `CarEffectsController.cs`: Yields engine audio exclusively to `VehicleAudioController` when present (`Awake()` forces `playOnAwake=false`), drives horn (`OnPlayerHornHonked`), skid/dirt particles, and impact SFX (with `2.0s` startup guard).
- `CarCustomizationApplier.cs`, `VehicleCustomizationConfig.cs`, `VehicleCustomizationData.cs`: 9-category customization (`BodyColor`, `AlloyWheels`, `Tires`, `Headlights`, `FrontGrille`, `Fender`, `WindowTint` with URP Transparent surface setup, rotation-independent `NumberPlate`, raised/enlarged `RearWindowText`).
- `CarContactShadow.cs`: Grounded contact shadow quad (uses `DestroyImmediate` on primitive collider to prevent dynamic-Rigidbody concave collider errors).
- `VehicleThermalSystem.cs`, `HillStartAndChockSystem.cs`, `TyreAndSurfaceSystem.cs`, `SurfaceDetector.cs`, `FuelSystem.cs`, `WaterWadingHandler.cs`, `CockpitDashboardAnimator.cs`, `CarEvents.cs`, `VehicleCatalog.cs`.

### Gameplay & Unified Traffic (`Assets/_Project/Scripts/Gameplay/`)
- `PlayerVehicleSpawner.cs` (`[DefaultExecutionOrder(-200)]`): Immediately disables scene `existingCar` before `Destroy()`, instantiates selected vehicle from `Resources/Vehicles/`, calls `ConfigureCarComponents()` **before** `BindAllSystems()` (so HUD/Camera/Input see all dynamic components), and binds all scene managers.
- `RouteProgressManager.cs`: Tracks spline progress, checkpoints/respawn, 1–3 star ratings, best climb times, live 100m odometer tracking (`AddDriveStats` + `MissionManager.RecordDistance`), and summit Coin/XP/Mission completion rewards.
- `Traffic/EncounterDirector.cs`: Unified traffic pool & streaming manager active on all 5 gameplay maps (`MapTrafficConfigSO` auto-loaded + scene-wired, 12–19 traffic prefabs, strips stray player controllers & `playOnAwake`, exposes `IsOncomingTrafficEnabled` with live `DespawnAllOncomingAgents()`).
- `Traffic/KinematicTrafficAgent.cs`, `Traffic/RoadData.cs`, `Traffic/PassingBayRegistry.cs`, `Traffic/MapTrafficConfigSO.cs`, `Traffic/IYieldDecisionPolicy.cs`.
- Legacy (Deactivated in scenes, kept for reference): `SingleLaneTrafficManager.cs`, `SingleLaneTrafficCar.cs`, `OncomingTrafficCar.cs`, `OverheadTrafficBillboard.cs`.

### Camera, Input, Environment, UI & Editor
- `Camera/`: `CameraManager.cs`, `ChaseCameraController.cs`, `FixedAnchorCameraRig.cs` (reads `CarSpecSO.fpvCameraLocalOffset` + `nearClipPlane = 0.08f`), `TouchOrbitZone.cs`.
- `Input/`: `CarInputProvider.cs` (speed-dependent steering damping `1.0x -> 0.68x`, `MoveTowards` smoothing, `ReverseButtonHeld` & clean release, `PositionHornOppositeSteering()` synced inside `ApplySteeringSideLayout()`).
- `UI/`: `MainMenuController.cs` (5-button vertical menu, full-screen Route/Settings pages, `OncomingTrafficToggleBtn`, top-left `ProgressionHudBar` + `MissionsPopup`, bottom-left `GarageActionBtn` `UNLOCK / GARAGE UPGRADES` + 4-stat upgrade popup with `UI_Click`/`UI_Unlock` SFX), `DriveHudController.cs` (in-game `TRAFFIC: ONCOMING ON/OFF` toggle, `qualityButton` wired on 5/5 maps, Checkpoint PB Delta, Summit Coins/XP/Level display, Mission Complete banner), `MountainMiniMapUI.cs` (zero-GC heading-up route/bay/traffic radar), `ReverseAssistUI.cs` (rear clearance sensor bar while reversing), `VehicleCustomizeUI.cs`, `VehicleSetupPanel.cs`, `InteractiveTurntable.cs`, `TouchSteeringWheel.cs`, `HoldButton.cs`, `CliffEdgeHudUI.cs`, `SafeAreaFitter.cs`, `DebugPanel.cs`, `DriveDiagnostics.cs`, `StuckProbe.cs`.
- `Environment/`: `QualityPresetController.cs` (guards shared URP asset mutation in Editor PlayMode), `WeatherAndAtmosphereController.cs`, `HimalayanAmbienceController.cs`, `RiverWaterFlowAnimator.cs` (handles both `Vector` and `Float` `_FlowSpeed` shader property types), `WaterCrossingVolume.cs`, `RoadsideLivestock.cs`, `UttarakhandRouteConfig.cs`.
- `Editor/`: Map generators (`UttarakhandRouteGenerator`, `DevprayagRouteGenerator`, `HaldwaniNainitalGenerator`, `JoshimathBugyalRouteGenerator`), `MasterUpgradePassEditor.cs`, `AutopilotSceneAndAssetFixer.cs`, `BatchApkBuilder.cs`, `Step03TrafficUnifier.cs`, `Step04AudioSetup.cs`, `Phase1HomeAndCustomizeBuilder.cs`, `AndroidMobileOptimizer.cs`, `VehicleMeshBatcher.cs`, `MeshDecimatorAndLodUtility.cs`, `CarSpecValidator.cs`.
