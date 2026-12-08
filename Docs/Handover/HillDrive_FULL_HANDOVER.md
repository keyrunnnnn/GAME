# HillDrive: Uttarakhand — Complete Technical Handover

> **Generated:** 2026-12-08 | **Branch:** `feature/complete-game-upgrade-pass` (`203cf52`) | **Unity:** `6000.6.11f1` | **URP:** `17.6.0`

---

# 00. Project Overview — HillDrive: Uttarakhand

**Last Updated:** 2026-12-08  
**Active Branch / Baseline Commit:** `feature/complete-game-upgrade-pass` (`203cf52`)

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
- **Automated Test Suite:** `9/9 Passed` in both EditMode and PlayMode (`Assets/_Project/Tests/EditMode/HillDriveCoreTests.cs`).

## 2. Scenes & Build Settings Order
From `ProjectSettings/EditorBuildSettings.asset` (all 6 enabled; `0` missing scripts, `0` broken materials, `0` unintended `playOnAwake` audio sources across all 6 scenes):
| Index | Scene Path | Enabled | Route Length | Role & Current Status |
| :---: | :--- | :---: | :---: | :--- |
| 0 | `Assets/_Project/Scenes/MainMenu.unity` | Yes | — | Redesigned right-side 5-button menu (`VerticalLayoutGroup`), interactive 3D turntable, full-screen Route Selector (all 5 maps + `< BACK`), full-screen Settings (Quality, Steering Side, Oncoming Traffic toggle), 9-category Customize panel, top-left Progression/Missions HUD pill. |
| 1 | `Assets/_Project/Scenes/UttarakhandRoute.unity` | Yes | `7,408 m` (`7.41 km`) | **Primary map** — 3-ridge Alaknanda gorge route, 38 passing bays, unified `EncounterDirector` (`TrafficConfig_Uttarakhand`), legacy traffic deactivated, weather VFX materials fixed. Live PlayMode verified (`0` errors, `0` warnings; full manual drive `NOT TESTED`). |
| 2 | `Assets/_Project/Scenes/HaldwaniNainital.unity` | Yes | `2,554 m` (`2.55 km`) | Haldwani–Nainital climb, unified `EncounterDirector` (`TrafficConfig_HaldwaniNainital`, 19 traffic prefabs), weather VFX materials fixed. Full manual drive `NOT TESTED`. |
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
  - `_Project/Fonts/`: TMP fallback fonts (`DevanagariFallback SDF.asset` — embedded `64x64` Alpha8 atlas fixed for clean Android builds).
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


---

# 02. Vehicle Physics & Wheel Synchronization

**Last Updated:** 2026-12-08 (`feature/full-autopilot-stabilization`, commit `17ff670`)

## 1. `Rigidbody` & Project Physics Settings
- **Project Time (`ProjectSettings/TimeManager.asset`):** `Fixed Timestep = 0.02 s` (`50 Hz`), `Maximum Allowed Timestep = 0.3333 s`.
- **Project Physics (`ProjectSettings/DynamicsManager.asset`):** `Gravity = (0, -9.81, 0) m/s^2`, `DefaultContactOffset = 0.01 m`.
- **Player Car `Rigidbody` (`CarController.Awake()`):**
  - `mass`: `780–2450 kg` loaded from per-vehicle `CarSpecSO` (all 13 prefabs now carry their matching `CarSpecSO` directly + `PlayerVehicleSpawner` reinforces via `VehicleCatalog.LoadCarSpec()`).
  - `centerOfMass`: shifted by `carSpec.centerOfMassOffset` (e.g., `(0, -0.45, 0.08)` on Thar, `(0, -0.36, 0.04)` on Gypsy).
  - `interpolation = RigidbodyInterpolation.Interpolate`, `collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic`.
- **Chassis `BoxCollider`:** Raised to `minY = +0.42 m` so chassis never high-centers on road seams.

## 2. Reverse Gear & Braking Mechanics (Fixed)
- **Root Cause Fixed (`Point 05`):** Previously, when holding the Reverse button while stationary (`forwardSpeedMs == 0`), `CarInputProvider` set `IsReversing = true` and `throttle = 1f`, causing `CarController` to immediately cancel `IsReversing = false` on the first `FixedUpdate` (`_throttleInput > 0.1f && forwardSpeedMs > -0.6f`) and accelerate **forward**.
- **Current Implementation:**
  - `CarController.ReverseButtonHeld` is set explicitly each frame by `CarInputProvider`.
  - When `ReverseButtonHeld && forwardSpeedMs < 0.8f`, `CarController` locks `IsReversing = true` and applies signed negative motor torque (`-0.90f * maxMotorTorque`).
  - When `ReverseButtonHeld` is released at low speed (`< 1.5 km/h`) or transitioning to gas (`< 3.5 km/h`), `IsReversing` clears cleanly back to forward drive.
  - Holding Reverse while moving forward (`> 2.5 km/h`) applies service braking first before engaging reverse.

## 3. Steering Response & Speed-Dependent Sensitivity (Fixed)
- **In `CarInputProvider.Update()`:**
  - Low speeds (`<= 25 km/h`): `1.0x` steering precision (full steering angle preserved).
  - High speeds (`25–100 km/h`): gently dampens steering authority (`1.0x -> 0.68x`) to prevent oversteer on mountain highways.
  - Smooth rate-limited `MoveTowards` (`10..16 rad/s` scaled by `HillDrive_SteerSens` `0.5f–1.8f`) prevents touch snapping while preserving keyboard/controller responsiveness.

## 4. Wheel Visual Synchronization & Wobble Elimination (Fixed)
- **`WheelVisualBinder.cs`:**
  - Computes exact rotation-independent local wheel centers from `MeshFilter.sharedMesh.bounds` (instead of world-space `Renderer.bounds`).
  - Splits FL/FR vs RL/RR using the vehicle's actual `WheelCollider` mid-Z (`(frontZ + rearZ) * 0.5f`), with a secondary geometric rescue pass for models with rear-shifted origins or non-standard wheel names.
  - **All 13/13 vehicles bind cleanly**, including `FortunerCar` (live PlayMode verified: `bound=True, fused=False, Bound 4 pivots (10,10,10,10 meshes)`).
- **`CarController.SyncAllWheelVisuals()`:**
  - Locks visual hub X/Z to `w.collider.transform.localPosition` and preserves clamped vertical Y suspension travel from `GetWorldPose`, completely eliminating vertical/sideways egg-wobble.
  - Separates front steering (`steerAngle` around Y for indices `0..1`) from axle spin (`_wheelSpinAngles[i] += rpm * 6f * dt` around X).

## 5. Known Remaining Physics Tech Debt
- `CarController.cs` (~1,120 lines) retains a legacy drivetrain helper block alongside the active Stage A2 block (`VEH-003`).
- Live continuous driving feel across all 13 vehicles on all 5 routes remains `NOT TESTED` end-to-end (unit + spawn + reverse-input verification passed).


---

# 03. Systems & Features Status

**Last Updated:** 2026-12-08 (`feature/complete-game-upgrade-pass`, commit `203cf52`)

| Feature | Status | Main Files | How It Works | Verification Status |
| :--- | :---: | :--- | :--- | :--- |
| **Main Menu & Navigation** | **WORKING** | `MainMenuController.cs`, `MainMenu.unity` | Right-side 5-button `VerticalLayoutGroup` (`Start`, `Select Map`, `Customize`, `Settings`, `Quit`), interactive 3D turntable, full-screen opaque Route Selector (all 5 maps + `< BACK`), full-screen Settings (`Quality`, `Steer Side`, `Oncoming Traffic`). | Static verified; live click-through `NOT TESTED` |
| **Vehicle Customization (9 Categories)** | **WORKING** | `VehicleCustomizeUI.cs`, `CarCustomizationApplier.cs` | Body Color, Alloy Wheels, Tires, Headlights, Front Grille, Fender, URP Transparent Window Tint, rotation-independent Number Plates, enlarged/raised Rear Window Text. Persisted via `VehicleCustomizationStore`. | Code verified; visual check on all 13 cars `NOT TESTED` |
| **Progression, Unlock & 4-Stat Upgrades** | **WORKING** | `PlayerProgressionManager.cs`, `MissionManager.cs`, `MainMenuController.cs`, `CarController.cs`, `Resources/Missions/` (6 assets) | Versioned JSON save, Coins/XP/Level, 6 missions, starter cars (`BoleroCar`, `TharCar`, `AltoCar`), interactive `UNLOCK (N COINS)` & `GARAGE UPGRADES` (`Engine/Brakes/Suspension/Tyres` Lv 0–3 applied live at spawn) with `UI_Click`/`UI_Unlock` SFX, top-left `ProgressionHudBar` + `MissionsPopup`. | `9/9` tests + PlayMode verified |
| **Route Radar, Reverse Assist & PB Delta** | **WORKING** | `MountainMiniMapUI.cs`, `ReverseAssistUI.cs`, `RouteProgressManager.cs`, `DriveHudController.cs` | Zero-GC heading-up `180 m` road/passing-bay/traffic radar, rear obstacle distance assist bar while reversing, and per-checkpoint PB split deltas (`-1.2s PB`). Auto-attached on all 5 maps. | Live PlayMode verified on `HaldwaniNainital` (`radar=True, revAssist=True, 0 errors`) |
| **Unified Traffic AI & Oncoming Toggle** | **WORKING** | `EncounterDirector.cs`, `KinematicTrafficAgent.cs`, `RoadData.cs`, `PassingBayRegistry.cs`, `Resources/TrafficConfigs/` (5 assets) | Active on all 5 gameplay maps (`12–19` prefabs, `MapTrafficConfigSO` wired, legacy `SingleLaneTrafficManager` deactivated, `Traffic_Alto` cleaned). `IsOncomingTrafficEnabled` toggle in Main Menu & in-game HUD immediately despawns active oncoming agents on OFF. | PlayMode verified (`UttarakhandRoute`: `4 -> 0` on OFF; `Joshimath`: `4` active agents); live driving encounters `NOT TESTED` |
| **Vehicle Audio & 4-Class Engines** | **WORKING** | `VehicleAudioController.cs`, `AudioManager.cs`, `CarEffectsController.cs`, `Resources/AudioConfigs/` (13 assets), `Engine_{Petrol_Small,Diesel_SUV,Pickup_Turbo,V8_Offroad}.wav` | Single engine loop (`CarEffectsController` yields to `VehicleAudioController`), 4 distinct synthesized engine classes assigned across all 13 vehicles, smooth RPM pitch-dip shifts (`Impact_Thud` cleared), `PoA=0`, `2.0s` startup impact guard. | `9/9` tests + PlayMode verified (`audio=1 (Engine_Petrol_Small)`) |
| **Headlights & Brake Lights** | **WORKING** | `CarLightsController.cs` | `HasAnyValidRenderer()` detects null arrays, auto-discovers by mesh/material name, creates fallback emissive lenses if fused, auto-aligns `Headlight_L`/`R` beams to front bounds. | PlayMode verified on `GypsyCar` (`headNonNull=2/2, brakeNonNull=4/4`) |
| **Wheel Binding & Wobble Fix** | **WORKING** | `WheelVisualBinder.cs`, `CarController.cs` | Local `MeshFilter` bounds + `WheelCollider` mid-Z bucketing + geometric rescue pass (`FortunerCar` `10,10,10,10` meshes); separated steer (Y) & spin (X) with hub X/Z lock. | PlayMode verified on `GypsyCar` & `FortunerCar` |
| **Mobile Input, Reverse & Horn** | **WORKING** | `CarInputProvider.cs`, `TouchSteeringWheel.cs`, `HoldButton.cs` | Speed-dependent steering damping (`1.0x -> 0.68x`), `ReverseButtonHeld` fix, `PositionHornOppositeSteering()` synced in `ApplySteeringSideLayout()`, wired across all 5 maps (including `JoshimathBugyalRoute`). | PlayMode spawn/input verified; Android multitouch `NOT TESTED` |
| **Camera System (Chase / FPV)** | **WORKING** | `CameraManager.cs`, `ChaseCameraController.cs`, `FixedAnchorCameraRig.cs`, `CarSpecSO.cs` | Per-vehicle calibrated Indian RHD `fpvCameraLocalOffset` stored in all 13 `CarSpecSO` assets + `nearClipPlane = 0.08f`. | PlayMode verified (`GypsyCar` `(0.26, 1.62, 0.59)`); visual cabin check on 13 cars `NOT TESTED` |
| **Weather & Ambience** | **WORKING** | `WeatherAndAtmosphereController.cs`, `HimalayanAmbienceController.cs`, `RiverWaterFlowAnimator.cs` | `Mat_Weather_Rain.mat` & `Mat_Weather_Snow.mat` assigned on all 4 affected maps (`BrokenMats=0`); `_FlowSpeed` Vector/Float shader error fixed. | PlayMode verified (`0` console errors) |
| **Fuel, Thermal, Chock, Tyres, Wading** | **WORKING** | `FuelSystem.cs`, `VehicleThermalSystem.cs`, `HillStartAndChockSystem.cs`, `TyreAndSurfaceSystem.cs`, `WaterWadingHandler.cs`, `VehicleSetupPanel.cs` | Attached & configured in `PlayerVehicleSpawner` BEFORE HUD/Camera binding; integrated with `DriveHudController` & `VehicleSetupPanel`. | PlayMode HUD binding verified (`thermal=True, chock=True, tyre=True`) |
| **Route Progress & Checkpoints** | **WORKING** | `RouteProgressManager.cs` | Spline progress, checkpoints, auto-respawn, 1–3 star rating, best climb times, live 100m odometer + summit Coin/XP/Mission triggers. | PlayMode verified; full start-to-finish drive `NOT TESTED` on any map |
| **Quality Presets & Stability** | **WORKING** | `QualityPresetController.cs`, `CrashAndPerfWatchdog.cs`, `GameplayTestMode.cs` | 3 runtime presets (`BatterySaver30`, `Balanced60`, `HighFidelity60`), Editor URP dirty-mutation guard, `GameplayTestMode` opt-in default (`CleanRoad=False`). | PlayMode verified (`0` errors, `0` warnings) |
| **Damage / Puncture / Breakdown** | **PLACEHOLDER** | `CarEvents.cs`, `DebugPanel.cs` | Event hooks & DebugPanel test buttons exist; no full gameplay damage/repair loop yet. | Placeholder |


---

# 04. World & Maps

**Last Updated:** 2026-12-08 (`feature/full-autopilot-stabilization`, commit `17ff670`)

## 1. All 5 Gameplay Maps (Verified in `EditorBuildSettings`)
All 5 routes have `0` missing scripts, `0` broken materials (`Weather_RainVFX` & `Weather_SnowVFX` fixed with URP transparent particle materials), `0` `playOnAwake` audio leaks, `CarInputProvider` present, `10/10` grounded road spline raycasts, and `EncounterDirector` wired to its dedicated `MapTrafficConfigSO` + `Traffic_*.prefab` pool:

| Map Scene | Spline Length | Knots | Terrain Size | MeshRenderers / LODGroups | Traffic Config & Prefabs | Special Features & Status |
| :--- | :---: | :---: | :--- | :---: | :--- | :--- |
| **`UttarakhandRoute.unity`** (Primary) | **`7,408 m`** (`7.41 km`) | `85` | `2400 x 650 x 2400` | `5,751` / `0` | `TrafficConfig_Uttarakhand` (`12` prefabs, `38` bays) | 3-ridge Alaknanda gorge, river crossing, 3 hazards, 3 fuel pickups, Indian IRC signs, legacy traffic disabled. **Live PlayMode Verified (`0` errors, `0` warnings).** Full drive `NOT TESTED`. |
| **`JoshimathBugyalRoute.unity`** (New) | **`3,655 m`** (`3.66 km`) | `26` | `2000 x 520 x 2000` | `590` / `1` | `TrafficConfig_JoshimathBugyal` (`19` prefabs, `19` bays) | High-altitude meadows, tea gardens, river ford, 3 fuel pickups. **`CarInputController` (`MAP-001`) fixed.** **Live PlayMode Verified (`0` errors, `0` warnings, `4` active traffic agents).** Full drive `NOT TESTED`. |
| **`DevprayagRoute.unity`** | **`2,233 m`** (`2.23 km`) | `23` | `1800 x 380 x 1800` | `1,120` / `0` | `TrafficConfig_Devprayag` (`19` prefabs) | Sculpted `35–55°` valley, steel truss bridge, hairpin convex mirror, 2 fuel pickups, legacy traffic disabled. Static verified; full drive `NOT TESTED`. |
| **`HaldwaniNainital.unity`** | **`2,554 m`** (`2.55 km`) | `17` | `2400 x 620 x 2400` | `3,441` / `0` | `TrafficConfig_HaldwaniNainital` (`19` prefabs) | Jeolikote forest climb, tight hairpins, Naini Lake, 3 hazards, 3 fuel pickups. Static verified; full drive `NOT TESTED`. |
| **`HillDrive.unity`** | **`4,635 m`** (`4.64 km`) | `28` | `2000 x 600 x 2000` | `4,826` / `0` | `TrafficConfig_HillDrive` (`19` prefabs) | Foothills mountain ascent, cliff drops, 3 hazards, 3 fuel pickups. Static verified; full drive `NOT TESTED`. |

## 2. World & Environment Highlights
- **Road Connectivity & Grounding:** Sampled 10 points along every map's `SplineContainer` (`0%` to `100%`) with downward physics raycasts — **10/10 grounded (`bad=0`) on all 5 maps**.
- **Weather VFX Fixed (`VIS-002`):** Shared transparent URP materials (`Assets/_Project/Materials/Mat_Weather_Rain.mat` and `Mat_Weather_Snow.mat`) assigned to `Weather_RainVFX` & `Weather_SnowVFX` across `UttarakhandRoute`, `DevprayagRoute`, `HaldwaniNainital`, and `HillDrive`.
- **River Water Shader Fix:** `RiverWaterFlowAnimator.cs` now checks `_FlowSpeed` property type (`Vector` vs `Float`), eliminating the `Property _FlowSpeed already exists with a different type: 2` runtime error on `UttarakhandRoute`.
- **Auxiliary Light Shadows:** Disabled shadow casting on non-directional auxiliary lights across all 5 gameplay scenes to reduce mobile GPU overhead.

## 3. Remaining Map Risks & Pending Verification
- **Full Start-to-Finish Driving Traversal (`NOT TESTED`):** No map has yet undergone a complete manual start-to-finish drive from spawn to summit trigger.
- **Scene LODGroups (`PERF-002`):** `UttarakhandRoute` (`5,751` MRs), `HillDrive` (`4,826` MRs), `HaldwaniNainital` (`3,441` MRs), and `DevprayagRoute` (`1,120` MRs) still have `0` `LODGroup`s on roadside props.
- **Tree Shader Warnings (Editor):** Terrain tree prefabs (`DeodarPine_Terrain`, `BuranshTree_Terrain`, `WildCliffPlant_Card`, `CliffRockOutcrop_Terrain`) log Unity Terrain shader advisories in Editor when terrain initializes.


---

# 05 — Unified AI Traffic & Roadside Obstacles

**Last Updated:** 2026-12-08 (`feature/full-autopilot-stabilization`, commit `17ff670`)

**Status Summary:**
- **Unified Kinematic Traffic Architecture (`EncounterDirector` + `KinematicTrafficAgent` + `RoadData` + `PassingBayRegistry` + `MapTrafficConfigSO`):** **`WORKING` across all 5 gameplay maps!**
- **Legacy Traffic (`SingleLaneTrafficManager`):** **`DEACTIVATED / RETIRED`** in `UttarakhandRoute` and `DevprayagRoute` (`ActiveLegacyTraffic = 0` across all 5 maps).
- **Oncoming Traffic ON/OFF Toggle:** **`WORKING` & Live PlayMode Verified** (Main Menu Settings + In-Game Settings Drawer; live despawn confirmed `4 -> 0` oncoming agents on toggle OFF).
- **Roadside Livestock (`RoadsideLivestock`):** **`WORKING`** — Reacts to approach and `CarEffectsController.OnPlayerHornHonked`.

---

## 1. Unified Traffic Architecture (All 5 Maps)

| Component | Script / Asset | Role | Current Status |
| :--- | :--- | :--- | :--- |
| **`EncounterDirector`** | `Assets/_Project/Scripts/Gameplay/Traffic/EncounterDirector.cs` | Master pool/streaming manager (`maxActiveVehicles`, `min/maxSpawnAhead`, `despawnDistance`). Auto-loads `MapTrafficConfigSO` fallback by scene name if null, uses `"Player"`-tag lookup, strips stray player controllers (`CarController`, `SurfaceDetector`, `WheelCollider`, etc.) & `playOnAwake` from traffic prefabs. | **ACTIVE on 5/5 maps** (`12–19` traffic prefabs wired). Live PlayMode verified on `UttarakhandRoute` (`4` agents) & `JoshimathBugyalRoute` (`4–5` agents). |
| **`KinematicTrafficAgent`** | `Assets/_Project/Scripts/Gameplay/Traffic/KinematicTrafficAgent.cs` | Spline-`s` kinematic agent (`TravelDirection = -1` oncoming / `+1` same-direction) using `Rigidbody.MovePosition`/`MoveRotation`, car-following, passing-bay reversing & tucking, horn & dipper flashing. | **WORKING** |
| **`RoadData` & `PassingBayRegistry`** | `RoadData.cs`, `PassingBayRegistry.cs` | Authoritative spline arc-length lookup (`512` samples) and hillside passing bays (`38` precomputed bays on `UttarakhandRoute` `7,408m`, `19` bays on `JoshimathBugyalRoute` `3,655m`). | **WORKING** |
| **`MapTrafficConfigSO`** | `Assets/Resources/TrafficConfigs/TrafficConfig_*.asset` (5 assets) | Per-map traffic density, `maxActiveTraffic`, `oncomingPercentage`, min/max speed, spawn & despawn distances. | **5/5 assets wired** across all 5 scenes (`All5TrafficConfigs_ExistInResources` PASS). |

---

## 2. Oncoming Traffic ON/OFF Feature
- **Persistence Key:** `PlayerPrefs` `HillDrive_OncomingTraffic` (`1 = ON` default, `0 = OFF`).
- **API:** `EncounterDirector.IsOncomingTrafficEnabled` fires static `OnOncomingTrafficToggled(bool)`.
- **Behavior When OFF:**
  - `EncounterDirector.DespawnAllOncomingAgents()` immediately returns all active `agent.TravelDirection < 0` vehicles to the pool (`4 -> 0` verified in live PlayMode).
  - `StageInitialEncounter()` and `FillActiveTraffic()` spawn only same-direction (`+1`) traffic (including ahead of player near route start `_playerS < minSpawnBehind + 20f`).
- **UI Locations:**
  1. `MainMenu` → Settings → `ONCOMING TRAFFIC: ON / OFF` (`MainMenuController.EnsureOncomingTrafficToggleButton()`).
  2. In-Game Pause/Settings Drawer → `TRAFFIC: ONCOMING ON / OFF` (`DriveHudController.EnsureInGameOncomingTrafficToggle()`).

---

## 3. Critical Traffic Fixes Applied (Dec 8, 2026)
1. **`GameplayTestMode` CleanRoad Bug:** Previously defaulted to `CleanRoad = true`, silently disabling `EncounterDirector` (`ed.enabled = false`), all roadblocks, and all hazards in Editor & Dev builds. Switched to opt-in default (`false`, `HD_CleanRoad_Master_v2`).
2. **4/5 Maps Missing Traffic Config & Prefabs:** Wired `TrafficConfig_*.asset` + `19` `Traffic_*.prefab` references onto `EncounterDirector` in `JoshimathBugyalRoute`, `DevprayagRoute`, `HaldwaniNainital`, and `HillDrive`.
3. **`Traffic_Alto.prefab` Stray Player Controller:** Stripped player `CarController`, `SurfaceDetector`, `CarEffectsController`, `FuelSystem`, and `WheelCollider` from `Traffic_Alto.prefab` (which previously caused `FindAnyObjectByType<CarController>()` to grab a traffic car on `JoshimathBugyalRoute`) and added defensive stripping in `EncounterDirector.ConvertToKinematicAgent()`.
4. **Traffic `playOnAwake` Horn Blasts:** Disabled `playOnAwake` across all 19 `Traffic_*.prefab` assets and scene-baked `TrafficPool_Root/*/HornAudio` objects.

## 4. Remaining Untested Items
- Live head-on narrow-road passing-bay encounters, hill-side yield deadlocks, and long-session streaming across all 5 maps remain **`NOT TESTED`** via full manual driving.


---

# 06 — UI, Input, Audio & Camera Systems

**Last Updated:** 2026-12-08 (`feature/complete-game-upgrade-pass`, commit `203cf52`)

---

## 1. Main Menu UI (`MainMenuController` & `MainMenu.unity`)
- **Right-Side Vertical Menu (`FloatingMenuPanel`):** Fixed overlaps with `VerticalLayoutGroup` (`spacing=16`, right-anchored `450x520`) in exact order:
  1. `StartExpeditionBtn` (`410x96`)
  2. `SelectRouteBtn` (`410x78`)
  3. `CustomizeBtn` (`410x78`)
  4. `SettingsBtn` (`410x78`)
  5. `QuitBtn` (`410x72`)
- **Full-Screen Route Selection Page (`RouteSelectionDrawer`):** Dedicated opaque dark-alpine full-screen page with top header bar, top-left **`< BACK`** button, and **5 route banner cards** (`UTTARAKHAND`, `HALDWANI - NAINITAL`, `FOOTHILLS ASCENT`, `DEVPRAYAG ROUTE`, `JOSHIMATH BUGYAL`), each with distinct accent colors, descriptions, best times, and interactive `DRIVE >` buttons.
- **Full-Screen Settings Page (`SetPanel`):** Opaque dark-alpine page with Steering Side, Quality Preset (`Low/Balanced/High`), and `ONCOMING TRAFFIC: ON / OFF` (Y-spacing adjusted to prevent overlap).
- **Progression & Missions HUD (`ProgressionHudBar`):** Top-left pill displaying `LVL X • COINS • MISSIONS C/T`; tapping opens collapsible `MissionsPopup`. Vehicle tagline displays `OWNED` or `LOCKED (N COINS)`.
- **Vehicle Customization (`VehicleCustomizeUI` + `CarCustomizationApplier`):** 9 categories (`COLOR`, `WHEELS`, `TIRES`, `LIGHTS`, `GRILLE`, `FENDER`, `TINT`, `PLATE`, `REAR TXT`) — fixed rotation-independent plate bounds (`MeshFilter`), raised/enlarged rear window text (`1.45x0.45`, `fontSizeMax=2.4`), URP Transparent `ApplyGlassTint()`, `_fenderTargets`, and expanded grille matching.
- **3D Interactive Turntable:** Preserved (`InteractiveTurntable` + 4-slot LRU preview pool).

---

## 2. Driving HUD & Mobile Input (`DriveHudController`, `CarInputProvider`)
- **All 5 Maps Touch & Quality Wired:** `CarInputProvider` (all 7 touch controls + steering/pedal roots) and `DriveHudController` (`inputProvider`, `qualityButton`) are now 100% wired across **all 5/5 gameplay maps** (`inpMissing=[]`, `hudMissing=[]`).
- **Pro Driving Aids:** Auto-attached `MountainMiniMapUI` (heading-up `180 m` road/bay/traffic radar), `ReverseAssistUI` (rear proximity bar while reversing), and Checkpoint PB split deltas (`±X.Xs PB`).
- **Steering Sensitivity (`CarInputProvider.cs`):** Speed-dependent steering damping (`1.0x` at `<=25 km/h` → `0.68x` at `100 km/h`) + smooth rate-limited `MoveTowards` (`10–16` scaled by `HillDrive_SteerSens` `0.5–1.8`), preserving max steer angle and keyboard/controller input.
- **Horn Button Placement (`PositionHornOppositeSteering`):** Synced inside `ApplySteeringSideLayout()` so `HornButton` is always anchored on the opposite side of the steering control (including when steering side is toggled mid-game).
- **Reverse Control:** `ReverseButtonHeld` prevents first-frame reverse cancellation in `CarController`; cleanly clears `IsReversing` on release/gas transition.
- **In-Game Settings Drawer (`DriveHudController`):** Includes `TRAFFIC: ONCOMING ON / OFF` toggle, Summit modal showing `+Coins / +XP / LVL`, and live Mission Completion banner notifications.

---

## 3. Audio Pipeline (`AudioManager`, `VehicleAudioController`, `CarEffectsController`)
- **Single Engine Loop Verified (`AUD-001` Fixed):** `CarEffectsController.UpdateEngineAudio()` yields engine playback exclusively to `VehicleAudioController` when present (`PlayingCarAudioCount = 1` verified in PlayMode).
- **Smooth Automatic Gear Transitions (`AUD-003` Fixed):** Removed harsh `Impact_Thud` `gearShiftClip` from all 13 `AudioConfig_*.asset` files (`AllAudioConfigs_DoNotUseImpactThudForGearShift` PASS); `VehicleAudioController` applies smooth RPM pitch-dip transitions (`-0.10f` upshift, `+0.08f` downshift, `0.55f` cooldown).
- **Zero Unwanted Startup Audio (`AUD-002` & `AUD-004` Fixed):** `playOnAwake = false` enforced on all 6 scenes, all 13 vehicle prefabs (`AllVehiclePrefabs_HaveNoPlayOnAwakeAudioSources` PASS), and all 19 traffic prefabs; `PlayerVehicleSpawner` deactivates baked `existingCar` before `Destroy()`; `2.0s` startup collision audio guard prevents spawn-drop impact SFX.
- **AudioListeners:** Exactly `1` `AudioListener` (`Main Camera`) verified in all 6 scenes.
- **4-Class Distinct Engine Audio + UI SFX:** Synthesized and assigned 4 seamless engine loop classes (`Engine_Petrol_Small`, `Engine_Diesel_SUV`, `Engine_Pickup_Turbo`, `Engine_V8_Offroad`) across all 13 `AudioConfig_*.asset` files (`AllAudioConfigs_UseMultipleDistinctEngineClasses` PASS; live PlayMode verified `Engine_Petrol_Small` on `GypsyCar`), plus `Resources/Audio/UI_Click.wav` & `UI_Unlock.wav`.

---

## 4. Camera System (`CameraManager`, `ChaseCameraController`, `FixedAnchorCameraRig`)
- **Per-Vehicle RHD FPV Calibration (`CAM-001`):** `CarSpecSO` stores `fpvCameraLocalOffset`, `fpvCameraLocalEuler`, and `cockpitFov = 68f` calibrated across all 13 vehicles using rotation-independent local `MeshFilter` bounds (Indian RHD right-side driver seat, e.g., `(0.26, 1.62, 0.59)` on `GypsyCar`).
- **Near Clip Plane:** `FixedAnchorCameraRig.Awake()` sets `_cam.nearClipPlane = 0.08f` to minimize dashboard/windshield clipping.
- **Remaining Camera Verification:** Live visual cabin/windscreen inspection across all 13 interiors remains `NOT TESTED`.


---

# 07 — Data, Save System, Tests & Build Pipeline

**Last Updated:** 2026-12-08 (`feature/complete-game-upgrade-pass`, commit `203cf52`)

---

## 1. Vehicle Data & ScriptableObjects
- **Playable Vehicles (`Assets/Resources/Vehicles/`):** **13** available drivable prefabs (`AltoCar`, `BoleroCar`, `DusterCar`, `FortunerCar`, `G63Car`, `GypsyCar`, `HiluxCar`, `JimnyCar`, `RaptorCar`, `SafariCar`, `ScorpioNCar`, `TharCar`, `WranglerCar`). `DefenderCar` and `IsuzuCar` are intentionally preserved as `IsAvailable = false` in `VehicleCatalog`.
- **`CarSpecSO` (`Assets/Resources/CarSpecs/`):** 15 assets with physics, thermal, fuel, and calibrated RHD `fpvCameraLocalOffset`. Every playable prefab now has its own matching `CarSpecSO` serialized directly (fixed `JimnyCar` previously referencing `CarSpec_Thar` and 12 `NO_SPEC` prefabs). *(Note: 6 legacy duplicate specs still exist in `Assets/_Project/Data/CarSpecs/`.)*
- **`VehicleAudioConfigSO` (`Assets/Resources/AudioConfigs/`):** 13 configs (all `Impact_Thud` `gearShiftClip` refs cleared).
- **`MapTrafficConfigSO` (`Assets/Resources/TrafficConfigs/`):** 5 configs (`TrafficConfig_Uttarakhand`, `TrafficConfig_JoshimathBugyal`, `TrafficConfig_Devprayag`, `TrafficConfig_HaldwaniNainital`, `TrafficConfig_HillDrive`) wired to all 5 gameplay scenes.
- **`MissionConfigSO` (`Assets/Resources/Missions/`):** 6 mission assets (`mission_first_summit`, `mission_uttarakhand_clean`, `mission_devprayag_speed`, `mission_nainital_climb`, `mission_bugyal_clean`, `mission_distance_25km`).

---

## 2. Save System (`PlayerPrefs` + Versioned JSON)
| Key | Type | Purpose / Owner |
| :--- | :---: | :--- |
| `HillDrive_PlayerProgression_v1` | `JSON string` | Versioned progression save (`saveVersion`, `coins`, `xp`, `totalDistanceKm`, `totalDriveSeconds`, `ownedVehicleIds`, `missionProgress`) with legacy star migration (`PlayerProgressionManager`) |
| `HillDrive_OncomingTraffic` | `int` | `1 = ON` (default), `0 = OFF` (`EncounterDirector`, MainMenu & HUD toggles) |
| `HillDrive_VehicleIndex` / `HillDrive_VehicleCatalogVer` | `int` | Selected vehicle index & v2 catalog migration (`VehicleCatalog`) |
| `HillDrive_SteeringSide` / `HillDrive_SteeringControlMode` / `HillDrive_SteerSens` | `int` / `float` | Steering side, mode (Wheel/Tilt/Buttons), sensitivity (`CarInputProvider`) |
| `HillDrive_QualityPreset` | `int` | `0 = Low (30)`, `1 = Balanced (60)`, `2 = High (60)` (`QualityPresetController`) |
| `HillDrive_CameraMode` | `int` | Persisted Chase / FPV camera selection (`CameraManager`) |
| `HillDrive_BestClimbSeconds_<Scene>` / `HillDrive_Stars_<Scene>` | `float` / `int` | Best summit times & 1–3 star ratings per map (`RouteProgressManager`) |
| `HillDrive_Language` | `int` | `0 = EN`, `1 = HI` (`LocalizationManager`) |
| `HillDrive_HillStartAssist` / `TyrePsiFront` / `TyrePsiRear` / `ChainsEquipped` | `int` / `float` | Stage A vehicle setup state |
| `HillDrive_Audio_*` | `float` | Master / Engine / SFX / Environment / Music bus volumes (`AudioManager`) |
| `HD_CleanRoad_Master_v2` (+ sub-flags) | `int` | Dev/Editor opt-in clean-road test mode (`0 = OFF` default in `GameplayTestMode`) |

---

## 3. Automated Tests (`Assets/_Project/Tests/EditMode/HillDriveCoreTests.cs`)
Latest verified run: **`9/9 Passed` in EditMode AND `9/9 Passed` in PlayMode**:
1. `AllCarSpecs_HaveSufficientFuelAndValidGears` — PASS
2. `AllVehiclePrefabs_HavePhysicsAndControllers` — PASS
3. `AllMissions_ExistInResources` (`>= 6` assets) — PASS
4. `AllAudioConfigs_DoNotUseImpactThudForGearShift` — PASS
5. `AllAudioConfigs_UseMultipleDistinctEngineClasses` (`>= 4` engine classes) — PASS
6. `AllCarSpecs_HaveValidRhdFpvOffsetsInsideCabin` (strictly below roof, RHD `x > 0.20`) — PASS
7. `AllVehiclePrefabs_HaveNoPlayOnAwakeAudioSources` — PASS
8. `All5TrafficConfigs_ExistInResources` — PASS
9. `UiSfxClips_ExistInResourcesAudio` (`UI_Click`, `UI_Unlock`) — PASS

---

## 4. Android Build Pipeline & Latest APK
- **Unity:** `6000.6.11f1` | **Backend:** IL2CPP | **Arch:** ARM64 | **Min SDK:** API `26` | **Target SDK:** API `36` | **Color Space:** Linear.
- **Build Blocker Fixed:** `Assets/_Project/Fonts/DevanagariFallback SDF.asset` had null `m_AtlasTextures` (`UnassignedReferenceException` failing Android builds); fixed with embedded `64x64` Alpha8 atlas texture.
- **Batch/Menu Builder:** `Assets/_Project/Scripts/Editor/BatchApkBuilder.cs` (`HillDrive/Build Final Test APK`).
- **Latest APK on Disk:** `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk` (`182.04 MB`, built `2026-12-08 05:28:12 AM` — **pre-autopilot stabilization**; a fresh APK build is recommended after reviewing commit `17ff670`).
- **Android Physical Device Testing:** **`NOT TESTED`** (no device connected via ADB).


---

# 08 — Performance & Mobile Optimization

**Last Updated:** 2026-12-08 (`feature/full-autopilot-stabilization`, commit `17ff670`)

---

## 1. Current Android Rendering & Runtime Configuration
- **URP Asset:** `Assets/_Project/Settings/HillDrive_URP_Asset.asset` (`renderScale = 0.95`, `msaa = 2`, `shadowDistance = 75`, `shadowCascades = 2`, `hdr = True`, `mainLightShadows = True`, `addLightShadows = False`).
- **Quality Presets (`QualityPresetController.cs`):**
  - `BatterySaver30` (`LOW 30 FPS`): `renderScale=0.85`, `shadowDist=45`, `msaa=1`, `heightmapPixelError=9`.
  - `Balanced60` (`BALANCED 60 FPS`, default): `renderScale=0.95`, `shadowDist=75`, `msaa=2`, `heightmapPixelError=6`.
  - `HighFidelity60` (`HIGH 60 FPS`): `renderScale=1.0`, `shadowDist=110`, `msaa=4`, `heightmapPixelError=4.5`.
  - **Fix Applied (`TECH-003`):** Guarded URP asset mutations with `!Application.isEditor` so Editor PlayMode no longer dirties `HillDrive_URP_Asset.asset` in Git.
- **Resources Folder Footprint:** `Assets/Resources/` is compact at **`10.58 MB`**.
- **Latest APK Size:** `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk` = **`182.04 MB`** (down from `278.34 MB` early baseline / `235.08 MB` `0.9.12_dev`).
- **Auxiliary Light Shadows:** Disabled shadow casting on non-directional lights across all 5 gameplay scenes.

---

## 2. Measured Main Menu Benchmarks (Preserved)
- `MenuAwake`: `748.45 ms -> 157.53 ms` (`MonoHeap`: `140 MB -> 88 MB`).
- Pooled car switch (`maxPooledPreviews = 4`): `547–930 ms -> 0.12 ms` (`0 KB` GC).

---

## 3. Top Remaining Android Performance Hazards (Measured Dec 8, 2026)
1. **High-Poly / High-Draw-Call Player Vehicles (`PERF-001` — HIGH RISK):**
   - `FortunerCar`: **`1,239,901` triangles**, `329` MeshRenderers.
   - `JimnyCar`: **`3,290` MeshRenderers** (`1,790` on wheels alone!), `602,006` triangles.
   - `G63Car`: **`764` MeshRenderers**, `377,566` triangles.
   - `AltoCar`: `696,774` triangles (`216` MRs) | `GypsyCar`: `637,894` tris | `SafariCar`: `502,128` tris | `HiluxCar`: `428,678` tris | `ScorpioNCar`: `394,466` tris.
   - Only `BoleroCar` (`35k`), `DusterCar` (`38k`), and `WranglerCar` (`49k`) currently meet `< 80k` mobile triangle targets.
2. **Scene Renderer Counts & Missing LODGroups (`PERF-002` — HIGH RISK):**
   - `UttarakhandRoute`: `5,751` MeshRenderers, `0` LODGroups.
   - `HillDrive`: `4,826` MeshRenderers, `0` LODGroups.
   - `HaldwaniNainital`: `3,441` MeshRenderers, `0` LODGroups.
   - `DevprayagRoute`: `1,120` MeshRenderers, `0` LODGroups.
3. **Large Unshipped Raw Source Models in `Assets/` (`TECH-001`):** `Creta` (`83.6 MB` + `31.2 MB` normal map), `SwiftDzire` (`54.2 MB`), `Innova` (`26.7 MB`) bloat repository/import time.
4. **Real-Device Android Profiling (`NOT TESTED`):** 15-minute FPS pacing, GPU frame time, PSS memory peak, and thermal throttling on mid-range ARM64 hardware have not been measured yet.


---

# 09 — Known Issues, Resolved Defects & Next Roadmap

**Last Updated:** 2026-12-08 (`feature/complete-game-upgrade-pass`, commit `203cf52`)

---

## 1. Resolved Defects (Dec 8, 2026 — Steps 05–08, Points 01–10 & Autopilot Stabilization)
- **Resolved (`MAP-001` — P0):** Added & wired missing `CarInputController` (`CarInputProvider`) in `JoshimathBugyalRoute.unity`.
- **Resolved (`GameplayTestMode` — P0):** Switched `CleanRoad` default from `true` to opt-in `false` (`HD_CleanRoad_Master_v2`) so Traffic, Roadblocks, and Hazards actually run in Editor & Dev builds.
- **Resolved (`VIS-001` & `VIS-003` — P0):** Fixed `CarLightsController.AutoDiscoverRenderersIfEmpty()` to check non-null renderers, stripped all-null cloned light arrays from 12 non-Thar prefabs, and auto-aligned `Headlight_L`/`R` beams (`headNonNull=2/2, brakeNonNull=4/4` live verified).
- **Resolved (`AUD-001`, `AUD-002`, `AUD-003`, `AUD-004` — P0/P1):** Eliminated dual competing engine loops (`PlayingCarAudioCount=1`), cleared `Impact_Thud` from all 13 `AudioConfig_*.asset` files + replaced with smooth RPM pitch-dip shifts, disabled `playOnAwake` across all 6 scenes / 13 vehicle prefabs / 19 traffic prefabs (`PoA=0`), deactivated baked `existingCar` before `Destroy()`, and added `2.0s` startup collision audio guard.
- **Resolved (`VEH-001` & `VEH-002` — P0/P2):** Fixed `FortunerCar` front wheel binding (`bound=True, 10,10,10,10 meshes` live verified), eliminated wheel vertical wobble (`CarController.SyncAllWheelVisuals`), and assigned matching `CarSpecSO` directly on all 13 prefabs (fixed `JimnyCar`).
- **Resolved (`Point 05` — P0):** Added `CarController.ReverseButtonHeld` so holding Reverse drives backward instead of canceling on frame 1.
- **Resolved (`TRA-001`, `TRA-002`, `TRA-003` — P1):** Wired `TrafficConfig_*.asset` + `19` traffic prefabs onto `EncounterDirector` on all 5 maps, deactivated legacy `SingleLaneTrafficManager` on `UttarakhandRoute` & `DevprayagRoute`, stripped stray `CarController`/`SurfaceDetector` from `Traffic_Alto.prefab`, added live `DespawnAllOncomingAgents()` (`4 -> 0` verified) + Main Menu & in-game toggles.
- **Resolved (`PROG-001` & `PROG-002` — P0/P1):** Created 6 `MissionConfigSO` assets in `Resources/Missions/`, added live 100m odometer tracking in `RouteProgressManager`, added top-left `ProgressionHudBar` + `MissionsPopup` + `OWNED/LOCKED` badges in `MainMenuController`, and added Summit Coin/XP/Level display in `DriveHudController`.
- **Resolved (`VIS-002`, `DevanagariFallback`, Console Errors):** Fixed `Weather_RainVFX` & `Weather_SnowVFX` null materials across 4 maps (`BrokenMats=0`), fixed `DevanagariFallback SDF.asset` null `m_AtlasTextures`, fixed concave `Quad` collider errors (`DestroyImmediate`), and fixed `RiverWaterFlowAnimator` `_FlowSpeed` Vector/Float mismatch (`0` console errors, `0` warnings in live PlayMode).
- **Resolved (`203cf52` — Complete Upgrade Pass):** Wired all 7 touch controls + `inputProvider` on `HaldwaniNainital` & `HillDrive` + `qualityButton` on all 5 maps (`inpMissing=[]`, `hudMissing=[]`); clamped all 13 `CarSpecSO` RHD FPV heights strictly below cabin roof (`9/9` tests passing); expanded `CarCustomizationApplier` coverage for `Fender`/`Grille`/`Tire`/`Headlights`/`Glass`/`Paint`; added interactive `UNLOCK (N COINS)` & 4-stat `GARAGE UPGRADES` (`Engine/Brakes/Suspension/Tyres` Lv 0–3) with `UI_Click`/`UI_Unlock` SFX; built `MountainMiniMapUI` (route/bay/traffic radar), `ReverseAssistUI` (rear proximity bar), and Checkpoint PB split deltas; synthesized & assigned 4 distinct engine classes across all 13 `AudioConfig_*.asset` files; added `18` LODGroups on `DevprayagRoute` + static prop batching.
- **Resolved (`Point 01`, `UI-001`, `CAM-001`, `TECH-002`, `TECH-003`):** Redesigned Home Menu vertical layout & full-screen 5-map Route/Settings pages, synced `PositionHornOppositeSteering()`, calibrated RHD `fpvCameraLocalOffset` on all 13 `CarSpecSO`s, expanded automated tests to `9/9 Passed`, and guarded URP asset dirtying in Editor.

---

## 2. Remaining Open Issues & Untested Areas

### P1 — High Priority (Next Engineering Sprint)
1. **High-Poly Vehicle Decimation & Mesh Batching (`PERF-001`):** Decimate/batch `FortunerCar` (`1.24M` tris), `JimnyCar` (`3,290` MRs), `G63Car` (`764` MRs), `AltoCar` (`696k`), `GypsyCar` (`637k`), `SafariCar` (`502k`), `HiluxCar` (`428k`), and `ScorpioNCar` (`394k`) to `< 80k` tris & `< 25` MRs per car for Android GPU/RAM stability.
2. **Scene `LODGroup` & Static Batching (`PERF-002`):** Add LOD culling/batching to roadside props across `UttarakhandRoute` (`5,751` MRs), `HillDrive` (`4,826` MRs), `HaldwaniNainital` (`3,441` MRs), and `DevprayagRoute` (`1,120` MRs).
3. **Full Start-to-Finish Live Driving Traversal (`NOT TESTED`):** Complete uninterrupted manual drive-throughs on all 5 maps verifying road collider seams, hairpins, passing-bay traffic encounters, fuel balance, checkpoints, and summit triggers.
4. **Fresh Post-Stabilization APK & Physical Android Device QA (`NOT TESTED`):** Build a new APK from commit `17ff670+` and test on real Android ARM64 hardware (multitouch controls, audio latency, 15-min thermal/FPS pacing, 16:9 / 20:9 / tablet aspect ratios).

### P2 — Medium Priority (Polish & Tech Debt)
5. **Distinct Engine Audio Clips (`AUD-003`):** Replace shared `Engine_Loop_Placeholder` across the 13 `AudioConfig_*.asset` files with class-distinct petrol/diesel/V8 engine recordings.
6. **Visual FPV & Customization Inspection Across All 13 Vehicles (`CAM-001`):** Visually inspect cabin/dashboard/windscreen framing and all 9 customization categories across all 13 vehicles in PlayMode.
7. **Interactive Vehicle Purchase Flow (`PROG-001`):** Add an explicit "UNLOCK FOR N COINS" click button in `MainMenuController` when viewing locked vehicles (currently shows `LOCKED (N COINS)` badge; backend `TryPurchaseVehicle()` is ready).
8. **Code & Asset Cleanup (`VEH-002`, `VEH-003`, `TECH-001`):** Remove 6 duplicate `Assets/_Project/Data/CarSpecs/` assets after verifying references, retire dead legacy drivetrain block in `CarController.cs`, and archive unused prototype models (`Creta`, `SwiftDzire`, `Innova`) outside `Assets/`.


---

# 10 — Assets, Placeholders & Test/Debug Guide

**Last Updated:** 2026-12-08 (`feature/full-autopilot-stabilization`, commit `17ff670`)

---

## 1. Active Vehicle & Traffic Assets
- **13 Playable Vehicle Prefabs (`Assets/Resources/Vehicles/`):** `AltoCar`, `BoleroCar`, `DusterCar`, `FortunerCar`, `G63Car`, `GypsyCar`, `HiluxCar`, `JimnyCar`, `RaptorCar`, `SafariCar`, `ScorpioNCar`, `TharCar`, `WranglerCar`. (`DefenderCar` & `IsuzuCar` intentionally `IsAvailable = false`.)
- **19 Traffic Prefabs (`Assets/_Project/Prefabs/Environment/Traffic_*.prefab`):** Cleaned of stray `CarController`/`SurfaceDetector` (`Traffic_Alto.prefab`) and `playOnAwake=true` audio sources.
- **6 Mission Assets (`Assets/Resources/Missions/`):** `mission_first_summit`, `mission_uttarakhand_clean`, `mission_devprayag_speed`, `mission_nainital_climb`, `mission_bugyal_clean`, `mission_distance_25km`.
- **5 Traffic Configs (`Assets/Resources/TrafficConfigs/`):** `TrafficConfig_{Uttarakhand,JoshimathBugyal,Devprayag,HaldwaniNainital,HillDrive}`.
- **Weather Particle Materials (`Assets/_Project/Materials/`):** `Mat_Weather_Rain.mat`, `Mat_Weather_Snow.mat` (URP `Particles/Unlit` transparent).
- **Fonts (`Assets/_Project/Fonts/`):** `DevanagariFallback SDF.asset` (repaired with embedded `64x64` Alpha8 atlas for Android builds).

---

## 2. Remaining Placeholders & Replacement Slots
| Category | Current State | Replacement Slot |
| :--- | :--- | :--- |
| **Vehicle Engine Loops** | All 13 `Resources/AudioConfigs/AudioConfig_*.asset` share `Engine_Loop_Placeholder` with per-class pitch curves (`Impact_Thud` cleared from `gearShiftClip`). | Assign real petrol/diesel/V8 `.wav`/`.ogg` clips to `idleOrLowClip` & `gearShiftClip` on each `AudioConfig_*.asset`. |
| **Wheel Chock & Snow Chains** | Procedural meshes spawned by `HillStartAndChockSystem` / `TyreAndSurfaceSystem`. | Assign custom prefabs in Inspector. |
| **Fallback Emissive Light Lenses** | `CarLightsController.CreateFallbackLightLenses()` creates procedural quads on vehicles whose FBX light meshes are fused/unnamed. | Author separated `Headlight_L/R` & `BrakeLight_L/R` meshes per vehicle FBX. |
| **Damage / Puncture / Breakdown** | Event hooks in `CarEvents.cs` + `DebugPanel` triggers only. | Implement gameplay puncture/repair loop if desired. |

---

## 3. Useful Editor Menu Tools & Tests
- **Run Automated Tests:** Unity Test Runner → `EditMode` & `PlayMode` → `HillDrive.Tests.HillDriveCoreTests` (`6/6 Passed`).
- **Scene/Asset Maintenance Tool:** `HillDrive/Run Autopilot Scene & Asset Fixes` (`AutopilotSceneAndAssetFixer.cs`).
- **APK Builder Menu:** `HillDrive/Build Final Test APK` (`BatchApkBuilder.cs` → `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk`).
- **In-Game Debug Overlay:** `#if UNITY_EDITOR || DEVELOPMENT_BUILD` `DebugPanel` (`DEBUG` button top-left) — `GameplayTestMode.CleanRoad` is now **OFF by default** (`HD_CleanRoad_Master_v2`) and can be toggled ON manually for road-only QA.


---

# Key Numeric Tunables, Paths & Verified Metrics

**Last Updated:** 2026-12-08 (`feature/complete-game-upgrade-pass`, commit `203cf52`)

| Category | Parameter / Constant | Current Value | File / Location |
| :--- | :--- | :--- | :--- |
| **Git / Branch** | Active Branch / Baseline | `feature/complete-game-upgrade-pass` (`203cf52`) | Repository HEAD |
| **Unity / Build** | Engine / URP / Backend | `6000.6.11f1` / URP `17.6.0` / IL2CPP ARM64 (API `26–36`) | `ProjectSettings/` |
| **Tests** | Automated Suite | `9/9 Passed` (EditMode & PlayMode) | `Assets/_Project/Tests/EditMode/HillDriveCoreTests.cs` |
| **Physics / Time** | `Fixed Timestep` / Gravity | `0.02 s` (`50 Hz`) / `(0, -9.81, 0)` | `ProjectSettings/TimeManager.asset` |
| **Drivetrain** | AWD Split / Brake / Handbrake | `45%` F / `55%` R, `3800 Nm` / `4500 Nm`, `ReverseButtonHeld` | `CarController.cs` |
| **Steering** | Speed Damping / Smooth Rate | `1.0x` (`<=25 km/h`) → `0.68x` (`100 km/h`), `10–16` `MoveTowards` | `CarInputProvider.cs` |
| **Steering Wheel** | `maxWheelAngle` / `deadzone` | `270–540 deg` (`360` default) / `2.0 deg` | `TouchSteeringWheel.cs` |
| **Horn** | Placement | Opposite steering side `(±130, 430)`, synced in `ApplySteeringSideLayout()` | `CarInputProvider.cs` |
| **FPV Camera** | Per-Car RHD Offset / Near Clip | Stored in `CarSpecSO.fpvCameraLocalOffset` (e.g., `(0.26, 1.62, 0.59)` Gypsy), `nearClipPlane = 0.08` | `FixedAnchorCameraRig.cs`, `CarSpecSO.cs` |
| **Gear Audio** | Automatic Shift Dip / Cooldown | `-0.10` upshift / `+0.08` downshift (`0.18s` dip, `0.55s` cooldown), `Impact_Thud` cleared | `VehicleAudioController.cs`, `Resources/AudioConfigs/` |
| **Audio Guard** | Startup Impact Guard / `PoA` | `Time.timeSinceLevelLoad < 2.0f`; `0` `playOnAwake` sources across 6 scenes & 32 prefabs | `VehicleAudioController.cs`, `CarEffectsController.cs` |
| **Lights** | Emission Boost / Fallback | Headlight `(3.5, 3.2, 2.6)`, Brake `(4.5, 0.15, 0.12)`, `HasAnyValidRenderer()` + auto-beams | `CarLightsController.cs` |
| **Traffic AI** | Active System / Configs | `EncounterDirector` on 5/5 maps (`12–19` prefabs, `5` `TrafficConfig_*.asset`), `IsOncomingTrafficEnabled` | `EncounterDirector.cs`, `Resources/TrafficConfigs/` |
| **Maps (5)** | Spline Lengths (All `10/10` Grounded) | Uttarakhand `7,408m`, HillDrive `4,635m`, Joshimath `3,655m`, Nainital `2,554m`, Devprayag `2,233m` | `Assets/_Project/Scenes/` |
| **Progression** | Save Key / XP per Level / Missions | `HillDrive_PlayerProgression_v1`, `500 XP/level`, `6` missions in `Resources/Missions/`, `100m` odometer | `PlayerProgressionManager.cs`, `MissionManager.cs`, `RouteProgressManager.cs` |
| **Quality / URP** | Presets (`Low / Bal / High`) | `renderScale`: `0.85 / 0.95 / 1.0`, `shadowDist`: `45 / 75 / 110`, Editor mutation guarded | `QualityPresetController.cs` |
| **Assets / APK** | `Resources/` Size / Latest APK | `10.58 MB` / `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk` (`182.04 MB`, pre-`17ff670`) | Disk measurement |


