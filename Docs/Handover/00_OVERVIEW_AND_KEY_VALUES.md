# 00. Overview, Key Values & Architecture

**Last Updated:** 2026-12-08 (fix/autopilot-all-v2 + UX/Physics/Camera/AI/Thermal Pass, APK 112.83 MB @ 21:59:58)

---

# 00. Project Overview â€” HillDrive: Uttarakhand

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`)  
**Active Branch / Baseline Commit:** `fix/autopilot-all-v2` (branched from `perf/perf-001-vehicle-decimation` @ `perf-001-done`)

## 1. Concept & Target Platform
- **Game Concept:** 3D off-road hill-driving and expedition simulator set across 5 Himalayan mountain routes in Uttarakhand (`UttarakhandRoute`, `HaldwaniNainital`, `HillDrive`, `DevprayagRoute`, `JoshimathBugyalRoute`). Features steep climbs, hairpin switchbacks, soft shoulders, sheer cliff edges, river crossings, broken road patches, unified oncoming/same-direction mountain traffic, 13 drivable Indian/off-road vehicles, 9-category vehicle customization, progression/missions economy, and realistic vehicle systems (thermal brake fade, engine overheating, tyre pressure, snow chains, hill-start assist, and wheel chock).
- **Target Platform:** Android (ARM64, Landscape).
- **Company / Product Name:** `Digitastic` / `HillDrive` (`ProjectSettings/ProjectSettings.asset`).
- **Version / Bundle:** `bundleVersion = 4.0.1`, `AndroidBundleVersionCode = 1`.
- **Unity Version:** `6000.6.11f1` (`ProjectSettings/ProjectVersion.txt`).
- **Render Pipeline:** Universal Render Pipeline (URP) `17.6.0` (`Assets/_Project/Settings/HillDrive_URP_Asset.asset`).
- **Scripting Backend & Target API:**
  - Scripting Backend: IL2CPP (`ARM64`, `AndroidTargetArchitectures: ARM64`).
  - Min SDK: Android 8.0 (`API 26`); Target SDK: `API 36` / Automatic.
  - Color Space: Linear (`m_ActiveColorSpace: 1`).
- **Automated Test Suite:** `18/18 Passed` in both EditMode and PlayMode (`Assets/_Project/Tests/EditMode/HillDriveCoreTests.cs`).
- **Recent Cleanups:** Completed `PERF-001` vehicle decimation (`10/10` high-poly vehicles reduced to `<= 64.3k` LOD0 tris and `<= 8` LOD0 MRs), `PERF-002` environment prop `LODGroup`s (`12` prefabs across `HillDrive`, `HaldwaniNainital`, `DevprayagRoute`), `A1` dead legacy drivetrain removal (`CarController.cs` `1005 -> 855` lines), `A2` raw model archival (`Creta`, `Innova`, `SwiftDzire` moved to `RawModels_Archive/`), and `A3` removal of 6 legacy duplicate `CarSpecSO` assets.

## 2. Scenes & Build Settings Order
From `ProjectSettings/EditorBuildSettings.asset` (all 6 enabled; `0` missing scripts, `0` broken materials, `0` unintended `playOnAwake` audio sources across all 6 scenes):
| Index | Scene Path | Enabled | Route Length | Role & Current Status |
| :---: | :--- | :---: | :---: | :--- |
| 0 | `Assets/_Project/Scenes/MainMenu.unity` | Yes | â€” | Redesigned right-side 5-button menu (`VerticalLayoutGroup`), interactive 3D turntable, full-screen Route Selector (all 5 maps + `< BACK`), full-screen Settings (Quality, Steering Side, Oncoming Traffic toggle), 9-category Customize panel, top-left Progression/Missions HUD pill. |
| 1 | `Assets/_Project/Scenes/UttarakhandRoute.unity` | Yes | `7,408 m` (`7.41 km`) | **Primary map** â€” 3-ridge Alaknanda gorge route, 38 passing bays, unified `EncounterDirector` (`TrafficConfig_Uttarakhand`), legacy traffic deactivated, weather VFX materials fixed. Live PlayMode verified (`0` errors, `0` warnings; full manual drive `NOT TESTED`). |
| 2 | `Assets/_Project/Scenes/HaldwaniNainital.unity` | Yes | `2,554 m` (`2.55 km`) | Haldwaniâ€“Nainital climb, unified `EncounterDirector` (`TrafficConfig_HaldwaniNainital`, 19 traffic prefabs), weather VFX materials fixed. Full manual drive `NOT TESTED`. |
| 3 | `Assets/_Project/Scenes/HillDrive.unity` | Yes | `4,635 m` (`4.64 km`) | Foothills ascent route, unified `EncounterDirector` (`TrafficConfig_HillDrive`, 19 traffic prefabs), weather VFX materials fixed. Full manual drive `NOT TESTED`. |
| 4 | `Assets/_Project/Scenes/DevprayagRoute.unity` | Yes | `2,233 m` (`2.23 km`) | Sculpted valley & steel truss bridge route, unified `EncounterDirector` (`TrafficConfig_Devprayag`, 19 traffic prefabs), legacy traffic deactivated, weather VFX materials fixed. Full manual drive `NOT TESTED`. |
| 5 | `Assets/_Project/Scenes/JoshimathBugyalRoute.unity` | Yes | `3,655 m` (`3.66 km`) | High-altitude alpine meadow & river ford route, `CarInputController` added & wired (`MAP-001` fixed), unified `EncounterDirector` (`TrafficConfig_JoshimathBugyal`, 19 traffic prefabs). Live PlayMode verified (`0` errors, `0` warnings; full manual drive `NOT TESTED`). |

## 3. Installed Packages (`Packages/manifest.json`)
| Package | Version | Actually Used? | Notes |
| :--- | :---: | :---: | :--- |
| `com.unity.render-pipelines.universal` | `17.6.0` | **Yes** | Active URP pipeline (`HillDrive_URP_Asset.asset`) |
| `com.unity.inputsystem` | `1.20.1` | **Yes** | `InputSystemUIInputModule`, `Keyboard`, `Accelerometer` in `CarInputProvider.cs` |
| `com.unity.splines` | `2.9.2` | **Yes** | `SplineContainer` / `SplineUtility` for roads, checkpoints, `RoadData`, `SurfaceDetector` |
| `com.unity.ugui` | `2.6.0` | **Yes** | All runtime HUD, MainMenu, Customize panel, and TextMeshPro UI |
| `com.unity.pipeline` | `1.0.1` | **Editor/MCP** | Automation/MCP tooling |
| `com.unity.ide.rider` / `visualstudio` | `3.1.0` / `2.0.27` | **IDE** | IDE integration |

*(Removed unused packages: `com.unity.cinemachine`, `com.unity.recorder`, `com.unity.learn.iet-framework`.)*

## 4. `Assets/` Folder Structure
- `Assets/_Project/`: All project-authored code, scenes, data, materials, audio, terrain, fonts, and models.
  - `_Project/Audio/`: Engine, ignition, horn, wind, birds, river, splash, wading, gravel, impact, cliff beep `.wav` clips.
  - `_Project/Fonts/`: TMP fallback fonts (`DevanagariFallback SDF.asset` â€” embedded `64x64` Alpha8 atlas fixed for clean Android builds).
  - `_Project/Materials/`: Road, shoulder, sheer-curb, water, vehicle, and weather particle materials (`Mat_Weather_Rain.mat`, `Mat_Weather_Snow.mat`).
  - `_Project/Models/`: Source 3D `.fbx` / `.obj` / `.glb` / `.dae` vehicle and environment models.
  - `_Project/Prefabs/`: Environment prefabs, 19 `Traffic_*.prefab` assets (cleaned of stray player controllers & `playOnAwake`), river crossing & roadblock prefabs.
  - `_Project/Scenes/`: `MainMenu` + 5 gameplay route scenes.
  - `_Project/Scripts/`: `Audio`, `Camera`, `Core`, `Editor`, `Environment`, `Gameplay` (including `Traffic`), `Input`, `Progression`, `UI`, `Vehicle`.
  - `_Project/Settings/`: `HillDrive_URP_Asset.asset` and volume profiles.
  - `_Project/Tests/EditMode/`: `HillDriveCoreTests.cs` (`6` automated tests).
- `Assets/Resources/` (`10.58 MB` total):
  - `Resources/Vehicles/`: **13** playable vehicle prefabs (`AltoCar`..`WranglerCar`), each with its own `CarSpecSO` assigned, `playOnAwake=false`, and clean `CarLightsController` refs. (`DefenderCar` and `IsuzuCar` preserved as `IsAvailable = false` in `VehicleCatalog`).
  - `Resources/Prefabs/Showcase/`: Lightweight visual-only showcase prefabs for MainMenu turntable.
  - `Resources/CarSpecs/`: 15 `CarSpecSO` assets with calibrated Indian RHD `fpvCameraLocalOffset`.
  - `Resources/AudioConfigs/`: 13 `VehicleAudioConfigSO` assets (cleaned of `Impact_Thud` on `gearShiftClip`).
  - `Resources/TrafficConfigs/`: 5 `MapTrafficConfigSO` assets (one per gameplay map).
  - `Resources/Missions/`: **6** `MissionConfigSO` assets (`CompleteRoute`, `NoFallClimb`, `TimeTrial`, `DistanceMilestone`).

---

# Key Numeric Tunables, Paths & Verified Metrics

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`)

| Category | Parameter / Constant | Current Value | File / Location |
| :--- | :--- | :--- | :--- |
| **Git / Branch** | Active Branch / Baseline | `fix/autopilot-all-v2` (from `perf-001-done`) | Repository HEAD |
| **Unity / Build** | Engine / URP / Backend | `6000.6.11f1` / URP `17.6.0` / IL2CPP ARM64 (API `26â€“36`) | `ProjectSettings/` |
| **Tests** | Automated Suite | `18/18 Passed` (EditMode & PlayMode) | `Assets/_Project/Tests/EditMode/HillDriveCoreTests.cs` |
| **Physics / Time** | `Fixed Timestep` / Gravity | `0.02 s` (`50 Hz`) / `(0, -9.81, 0)` | `ProjectSettings/TimeManager.asset` |
| **Drivetrain** | AWD Split / Brake / Handbrake | `45%` F / `55%` R, `3800 Nm` / `4500 Nm`, `ReverseButtonHeld` | `CarController.cs` |
| **Steering** | Speed Damping / Smooth Rate | `1.0x` (`<=25 km/h`) â†’ `0.68x` (`100 km/h`), `10â€“16` `MoveTowards` | `CarInputProvider.cs` |
| **Steering Wheel** | `maxWheelAngle` / `deadzone` | `270â€“540 deg` (`360` default) / `2.0 deg` | `TouchSteeringWheel.cs` |
| **Horn** | Placement | Opposite steering side `(Â±130, 430)`, synced in `ApplySteeringSideLayout()` | `CarInputProvider.cs` |
| **FPV Camera** | Per-Car RHD Offset / Near Clip | Stored in `CarSpecSO.fpvCameraLocalOffset` (e.g., `(0.26, 1.62, 0.59)` Gypsy), `nearClipPlane = 0.08` | `FixedAnchorCameraRig.cs`, `CarSpecSO.cs` |
| **Gear Audio** | Automatic Shift Dip / Cooldown | `-0.10` upshift / `+0.08` downshift (`0.18s` dip, `0.55s` cooldown), `Impact_Thud` cleared | `VehicleAudioController.cs`, `Resources/AudioConfigs/` |
| **Audio Guard** | Startup Impact Guard / `PoA` | `Time.timeSinceLevelLoad < 2.0f`; `0` `playOnAwake` sources across 6 scenes & 32 prefabs | `VehicleAudioController.cs`, `CarEffectsController.cs` |
| **Lights** | Emission Boost / Fallback | Headlight `(3.5, 3.2, 2.6)`, Brake `(4.5, 0.15, 0.12)`, `HasAnyValidRenderer()` + auto-beams | `CarLightsController.cs` |
| **Traffic AI** | Active System / Configs | `EncounterDirector` on 5/5 maps (`12â€“19` prefabs, `5` `TrafficConfig_*.asset`), `IsOncomingTrafficEnabled` | `EncounterDirector.cs`, `Resources/TrafficConfigs/` |
| **Maps (5)** | Spline Lengths (All `10/10` Grounded) | Uttarakhand `7,408m`, HillDrive `4,635m`, Joshimath `3,655m`, Nainital `2,554m`, Devprayag `2,233m` | `Assets/_Project/Scenes/` |
| **Progression** | Save Key / XP per Level / Missions | `HillDrive_PlayerProgression_v1`, `500 XP/level`, `6` missions in `Resources/Missions/`, `100m` odometer | `PlayerProgressionManager.cs`, `MissionManager.cs`, `RouteProgressManager.cs` |
| **Quality / URP** | Presets (`Low / Bal / High`) | `renderScale`: `0.85 / 0.95 / 1.0`, `shadowDist`: `45 / 75 / 110`, Editor mutation guarded | `QualityPresetController.cs` |
| **Assets / APK** | `Resources/` Size / Latest APK | `10.58 MB` / `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk` (`188.28 MB`, `2026-12-08 18:54:41`) | Disk measurement |

---

# 01. Architecture & Script Inventory

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`)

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
- `RouteProgressManager.cs`: Tracks spline progress, checkpoints/respawn, 1â€“3 star ratings, best climb times, live 100m odometer tracking (`AddDriveStats` + `MissionManager.RecordDistance`), and summit Coin/XP/Mission completion rewards.
- `Traffic/EncounterDirector.cs`: Unified traffic pool & streaming manager active on all 5 gameplay maps (`MapTrafficConfigSO` auto-loaded + scene-wired, 12â€“19 traffic prefabs, strips stray player controllers & `playOnAwake`, exposes `IsOncomingTrafficEnabled` with live `DespawnAllOncomingAgents()`).
- `Traffic/KinematicTrafficAgent.cs`, `Traffic/RoadData.cs`, `Traffic/PassingBayRegistry.cs`, `Traffic/MapTrafficConfigSO.cs`, `Traffic/IYieldDecisionPolicy.cs`.
- Legacy (Deactivated in scenes, kept for reference): `SingleLaneTrafficManager.cs`, `SingleLaneTrafficCar.cs`, `OncomingTrafficCar.cs`, `OverheadTrafficBillboard.cs`.

### Camera, Input, Environment, UI & Editor
- `Camera/`: `CameraManager.cs`, `ChaseCameraController.cs`, `FixedAnchorCameraRig.cs` (reads `CarSpecSO.fpvCameraLocalOffset` + `nearClipPlane = 0.08f`), `TouchOrbitZone.cs`.
- `Input/`: `CarInputProvider.cs` (speed-dependent steering damping `1.0x -> 0.68x`, `MoveTowards` smoothing, `ReverseButtonHeld` & clean release, `PositionHornOppositeSteering()` synced inside `ApplySteeringSideLayout()`).
- `UI/`: `MainMenuController.cs` (5-button vertical menu, full-screen Route/Settings pages, `OncomingTrafficToggleBtn`, top-left `ProgressionHudBar` + `MissionsPopup`, bottom-left `GarageActionBtn` `UNLOCK / GARAGE UPGRADES` + 4-stat upgrade popup with `UI_Click`/`UI_Unlock` SFX), `DriveHudController.cs` (in-game `TRAFFIC: ONCOMING ON/OFF` toggle, `qualityButton` wired on 5/5 maps, Checkpoint PB Delta, Summit Coins/XP/Level display, Mission Complete banner), `MountainMiniMapUI.cs` (zero-GC heading-up route/bay/traffic radar), `ReverseAssistUI.cs` (rear clearance sensor bar while reversing), `VehicleCustomizeUI.cs`, `VehicleSetupPanel.cs`, `InteractiveTurntable.cs`, `TouchSteeringWheel.cs`, `HoldButton.cs`, `CliffEdgeHudUI.cs`, `SafeAreaFitter.cs`, `DebugPanel.cs`, `DriveDiagnostics.cs`, `StuckProbe.cs`.
- `Environment/`: `QualityPresetController.cs` (guards shared URP asset mutation in Editor PlayMode), `WeatherAndAtmosphereController.cs`, `HimalayanAmbienceController.cs`, `RiverWaterFlowAnimator.cs` (handles both `Vector` and `Float` `_FlowSpeed` shader property types), `WaterCrossingVolume.cs`, `RoadsideLivestock.cs`, `UttarakhandRouteConfig.cs`.
- `Editor/`: Map generators (`UttarakhandRouteGenerator`, `DevprayagRouteGenerator`, `HaldwaniNainitalGenerator`, `JoshimathBugyalRouteGenerator`), `MasterUpgradePassEditor.cs`, `AutopilotSceneAndAssetFixer.cs`, `BatchApkBuilder.cs`, `Step03TrafficUnifier.cs`, `Step04AudioSetup.cs`, `Phase1HomeAndCustomizeBuilder.cs`, `AndroidMobileOptimizer.cs`, `VehicleMeshBatcher.cs`, `MeshDecimatorAndLodUtility.cs`, `CarSpecValidator.cs`.

