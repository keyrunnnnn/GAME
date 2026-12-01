# HillDrive — Complete Technical Handover

# 00. Project Overview — HillDrive: Uttarakhand

## 1. Concept & Target Platform
- **Game Concept:** 3D off-road hill-driving and expedition simulator set on narrow Himalayan single-lane mountain roads (Uttarakhand / Haldwani-Nainital / Himalayan Foothills). Features steep climbs, hairpin switchbacks, soft shoulders, sheer cliff edges, river crossings, broken road patches, oncoming mountain traffic, and realistic vehicle systems (thermal brake fade, engine overheating, tyre pressure, snow chains, hill-start assist, and wheel chock).
- **Target Platform:** Android (ARM64, Landscape).
- **Company / Product Name:** `Digitastic` / `HillDrive` (`ProjectSettings/ProjectSettings.asset`).
- **Version / Bundle:** `bundleVersion = 4.0.1`, `AndroidBundleVersionCode = 1` (`ProjectSettings/ProjectSettings.asset`).
- **Unity Version:** `6000.6.11f1` (`34837772f4f8`) (`ProjectSettings/ProjectVersion.txt`).
- **Render Pipeline:** Universal Render Pipeline (URP) `17.6.0` (`Assets/SourceFiles/Settings/Mobile_RPAsset.asset`).
- **Scripting Backend & Target API:**
  - Scripting Backend: IL2CPP (`BuildOptions.Il2CPP`, ARM64 `AndroidTargetArchitectures: 2`).
  - Min SDK: Android 8.0 (`AndroidMinSdkVersion: 26`); Target SDK: Automatic (`AndroidTargetSdkVersion: 0`).
  - Color Space: Linear (`m_ActiveColorSpace: 1`).

## 2. Scenes & Build Settings Order
From `ProjectSettings/EditorBuildSettings.asset`:
| Index | Scene Path | Enabled | Role | Status |
| :---: | :--- | :---: | :--- | :--- |
| 0 | `Assets/_Project/Scenes/MainMenu.unity` | Yes | Home screen, 3D turntable car selector, map & settings drawers | WORKING (optimized) |
| 1 | `Assets/_Project/Scenes/UttarakhandRoute.unity` | Yes | **Primary focus map** — 7.40 km (7,404 m) 3-ridge Himalayan route | WORKING / PARTIAL (AI R1–R2 done, R3–R5 pending) |
| 2 | `Assets/_Project/Scenes/HaldwaniNainital.unity` | Yes | 2.6 km Haldwani–Nainital mountain climb | WORKING (repaired; uses older HUD layout) |
| 3 | `Assets/_Project/Scenes/HillDrive.unity` | Yes | 4.6 km Himalayan Foothills original route | WORKING (repaired; uses older HUD layout) |

## 3. Installed Packages (`Packages/manifest.json`)
| Package | Version | Actually Used? | Notes |
| :--- | :---: | :---: | :--- |
| `com.unity.render-pipelines.universal` | `17.6.0` | **Yes** | Active URP pipeline (`Mobile_RPAsset.asset`, `Mobile_Renderer.asset`) |
| `com.unity.inputsystem` | `1.20.1` | **Yes** | `InputSystemUIInputModule`, `Keyboard`, `Accelerometer` in `CarInputProvider.cs` |
| `com.unity.splines` | `2.9.2` | **Yes** | `SplineContainer` / `SplineUtility` for roads, checkpoints, `RoadData`, `SurfaceDetector` |
| `com.unity.ugui` | `2.6.0` | **Yes** | All runtime HUD, MainMenu, and TextMeshPro UI |
| `com.unity.cinemachine` | `6.6.0` | **No** | Installed, but camera uses custom `CameraManager` + `ChaseCameraController` |
| `com.unity.recorder` | `5.1.8` | **No** | Editor-only recording package |
| `com.unity.learn.iet-framework` | `6.0.7` | **No** | Template leftover |
| `com.unity.pipeline` | `1.0.1` | **Editor/MCP** | Automation/build pipeline tooling |
| `com.unity.ide.rider` / `visualstudio` | `3.1.0` / `2.0.27` | **IDE** | IDE integration |

## 4. `Assets/` Folder Structure
- `Assets/_Project/`: All project-authored code, scenes, data, materials, audio, terrain, and models.
  - `_Project/Data/CarSpecs/`: `CarSpecSO` ScriptableObject assets (`CarSpec_Thar.asset`, `CarSpec_Bolero.asset`, `CarSpec_Alto.asset`, `CarSpec_Wrangler.asset`, `CarSpec_Duster.asset`, `CarSpec_G63.asset`).
  - `_Project/Audio/`: Synthesized/custom `.wav` clips (ignition, engine loop, horn, birds, wind, river, splash, wading, gravel, impact, cliff beep).
  - `_Project/Materials/`: Road, shoulder, sheer-curb, blob shadow, water, and vehicle materials (`PhysicMaterial_SoftShoulder`, `PhysicMaterial_PavedAsphalt`).
  - `_Project/Models/`: Imported 3D `.fbx` / `.obj` vehicle assets (17 vehicles + Thar) and props.
  - `_Project/Prefabs/`: Environment prefabs, 17 `Traffic_*.prefab` assets, river crossing & roadblock prefabs.
  - `_Project/Scenes/`: `MainMenu.unity`, `UttarakhandRoute.unity`, `HaldwaniNainital.unity`, `HillDrive.unity`.
  - `_Project/Scripts/`: All C# runtime and Editor scripts (`Camera`, `Core`, `Editor`, `Environment`, `Gameplay`, `Input`, `UI`, `Vehicle`).
  - `_Project/Terrain/`: TerrainData assets and generated road/shoulder mesh assets.
  - `_Project/UI/`: UI sprites (`SteeringWheel.png`, `MenuBlobShadow.png`).
- `Assets/Resources/`: Runtime-loaded assets via `Resources.Load`:
  - `Resources/Vehicles/`: 15 playable vehicle prefabs (`TharCar.prefab` .. `AltoCar.prefab`).
  - `Resources/Prefabs/Showcase/`: 15 visual-only menu preview prefabs (`Showcase_TharCar.prefab` .. `Showcase_AltoCar.prefab`).
- `Assets/SourceFiles/`: Template/starter URP settings, skyboxes, and unused starter SFX/robot files.
- `Assets/Audio/`, `Materials/`, `Prefabs/`, `Scenes/`, `Skyboxes/`, `UI/`, `VFX/`: Legacy/template root folders; active project assets live under `Assets/_Project/` and `Assets/Resources/`.
- `Assets/TextMesh Pro/`: TMP fonts and settings (`LiberationSans SDF`).


---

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


---

# 02. Vehicle Physics

## 1. `Rigidbody` & Project Physics Settings
- **Project Time (`ProjectSettings/TimeManager.asset`):** `Fixed Timestep = 0.02 s` (50 Hz), `Maximum Allowed Timestep = 0.3333 s`.
- **Project Physics (`ProjectSettings/DynamicsManager.asset`):** `Gravity = (0, -9.81, 0) m/s^2`, `DefaultSolverIterations = 6`, `DefaultSolverVelocityIterations = 1`, `DefaultContactOffset = 0.01 m`, `DefaultMaxAngularSpeed = 50 rad/s`, `LayerCollisionMatrix = all layers collide (0xfff...)`.
- **Player Car `Rigidbody` (`CarController.Awake()`):**
  - `mass`: `780–2350 kg` (per car, e.g., `TharCar = 1750 kg`).
  - `linearDamping` (drag): `0.06` (`CarController`), `angularDamping`: `0.65`.
  - `centerOfMass`: shifted by `centerOfMassOffset` (e.g., `(0, -0.45, 0.08)` on Thar) to prevent tipping on hairpins.
  - `interpolation = RigidbodyInterpolation.Interpolate`, `collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic`.
- **Chassis `BoxCollider`:** Raised to `minY = +0.42 m` (`center.y = 1.135`, `size.y = 1.43` on Thar) so chassis never scrapes or high-centers on road seams.

## 2. `WheelCollider` Tuning (`CarController.ApplyWheelTuning()`)
On `TharCar.prefab`: `radius = 0.423 m`, `suspensionDistance = 0.24 m`, `targetPosition = 0.45`.
- `suspensionSpring.spring = 38000 N/m`, `suspensionSpring.damper = 5200 Ns/m` (overridden by `CarSpecSO`).
- `forwardFriction.stiffness = 1.45 * _surfaceGripMultiplier * _hazardGripMultiplier`.
- `sidewaysFriction.stiffness = (isFront ? 1.55 : 1.55 * 0.96) * _surfaceGripMultiplier * _hazardGripMultiplier`.

## 3. Core Drive Loop (`CarController.ApplyRealisticDriveAndBrakes()`)
```csharp
if (IsReversing)
{
    if (_throttleInput > 0.05f && SpeedKmh < maxReverseSpeedKmh)
        totalMotorTorque = -_throttleInput * maxMotorTorque * 0.90f * EngineThermalPowerMultiplier;
    if (_brakeInput > 0.05f)
    {
        brakeTorque = _brakeInput * maxBrakeTorque * BrakeFadeMultiplier;
        if (forwardSpeedMs < 0.8f && forwardSpeedMs > -0.8f)
            brakeTorque = Mathf.Max(brakeTorque, handbrakeTorque);
    }
}
else
{
    if (_throttleInput > 0.05f && SpeedKmh < topSpeed)
    {
        float curveMult = realisticTorqueCurve.Evaluate(CurrentRpm);
        float gearLeverage = (CurrentGearIndex == 0 || IsReversing) ? 1.75f : (CurrentGearIndex == 1 ? 1.35f : 1.0f);
        float gearMult = sixSpeedRatios[CurrentGearIndex] / sixSpeedRatios[0];
        totalMotorTorque = _throttleInput * maxMotorTorque * transferMultiplier * gearLeverage
                         * Mathf.Lerp(0.65f, 1.0f, gearMult) * curveMult * (1f - EngineStrain * 0.20f) * EngineThermalPowerMultiplier;
    }
}
```
- **Drivetrain Simplification (Brief #2 Phase 5):** `ApplyTorqueToAxles()` currently forces **permanent All-Wheel Drive** (`45%` front / `55%` rear, split equally `50/50` across left/right wheels) regardless of `mode4WD` or `diffLockEnabled`.
- **Gearbox:** 6-speed ratios `{ 4.15, 2.75, 1.85, 1.35, 1.00, 0.78 }`, `finalDriveRatio = 3.85`, `reverseGearRatio = 3.40`, `idleRpm = 900`, `maxRpm = 6200`, `upshiftRpm = 5100`, `downshiftRpm = 2150`, `gearShiftDuration = 0.30 s`.
- **Engine Braking & HDC:** Off-throttle descent (`PitchAngle < -3.0 deg`) applies `engineBrakingCompressionTorque = 650 Nm * (ratio / ratio0) * (0.8 + 0.6 * descentFactor)`. Optional HDC caps descent at `10 km/h` (or `6 km/h` in 4L) up to `3200 Nm`.
- **Clutch / Stall:** `allowStalling = false` by default; `IsEngineStalled` only triggers on water hydro-lock (`> 0.60 m`) or critical thermal shutdown (`>= 135 deg C`).

## 4. Steering, Braking, Stability & Reset
- **Steering:** Speed-sensitive max angle lerping from `28 deg` (`0 km/h`) to `9.5 deg` (`>= 70 km/h`), exponent `1.35`, smooth speed `5.5`. Supports `TouchSteeringWheel`, `Tilt` (accelerometer `sensitivity = 1.45`, `deadzone = 0.06`), and `Buttons`.
- **Braking:** `maxBrakeTorque = 3800 Nm`, `handbrakeTorque = 4500 Nm`. Single Brake button acts as service brake while moving and holding brake when `|forwardSpeedMs| < 0.8 m/s`.
- **Stability:** Anti-roll bars (`6500` front / `5500` rear), velocity-proportional downforce (`35 * speed`), slope auto-hold (`2200 Nm` when `slope <= 28 deg`, `speed < 1.2 m/s`, `_throttleInput < 0.08`).
- **Reset (`ResetCar()`):** Resets to `PlayerVehicleSpawner.InitialSpawnPosition` (or lifts `1.6 m` upright), zeroes velocities, resets gear/RPM/stall.

## 5. Surface, Edge-Fall, Thermal & Tyre Systems
- **Edge Physics (`SurfaceDetector.cs`):**
  - **65% Sloped Shoulder:** 1 tyre off edge never falls; fall triggers only when `areTwoWheelsSameSideOffEdge && isCenterOfMassOverEdge` (`CoM > safeHalfWidth + 0.65 m`) or `tilt > 42 deg` for `> 1.2 s`. Auto-respawns at last checkpoint or road centerline if drop `> 22 m` (`fallDropThresholdMeters`) or falling `> 4.5 s`.
  - **35% Sheer Vertical Cut (`UttarakhandRouteConfig.IsSheerCutNormalized(t)`):** `t in [0.14..0.25], [0.45..0.57], [0.76..0.88]`. Any 1 tyre off the sheer edge (`totalOffCount >= 1`) triggers immediate unrecoverable drop (`11.5 m/s^2`).
- **Thermal Model (`VehicleThermalSystem.cs`):**
  - Sea-level `25 C` dropping `6.5 C / 1000 m`.
  - Brakes heat via `brakeHeatRate = 28`, cool via air (`0.45`) + ambient (`0.08`). Fade starts at `230 C`, bottoms out at `0.40x` at `480 C`.
  - Engine normal `90 C`, warning `115 C`, power loss at `125 C` (down to `0.40x`), forced shutdown at `135 C`.
- **Tyre Pressure & Chains (`TyreAndSurfaceSystem.cs`):**
  - 8 surfaces (`Tarmac` `1.45/1.55`, `WetTarmac` `1.10/1.18`, `GravelSoil` `0.85/0.90`, `SoftShoulder` `0.55/0.60`, `Mud` `0.45/0.48`, `RiverRocks` `0.68/0.72`, `Snow` `0.38/0.42`, `Ice` `0.18/0.20`).
  - Low PSI (`15–22`) gives up to `+25%` grip on loose terrain with higher drag; high PSI (`34–40`) reduces tarmac drag.
  - Snow chains boost Snow (`+75%`), Ice (`+85%`), Mud (`+35%`), but penalize dry tarmac top speed.

## 6. Per-Car Specifications (`CarSpecFactory.cs` & `VehicleCatalog.cs`)
| Vehicle ID | Display Name | Mass (kg) | Max Torque (Nm) | Top Speed (km/h) | Brake / H-Brake (Nm) | Tank (L) / Duration (s) |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| `TharCar` | Mahindra Thar 4x4 | 1750 | 2400 | 110 | 3800 / 4500 | 57 L / 420 s |
| `BoleroCar` | Mahindra Bolero | 1880 | 2750 | 102 | 4200 / 4800 | 60 L / 450 s |
| `AltoCar` | Maruti Alto 800 | 780 | 1250 | 118 | 2200 / 2800 | 35 L / 540 s |
| `WranglerCar` | Jeep Wrangler Rubicon | 1820 | 2650 | 116 | 4000 / 4600 | 68 L / 430 s |
| `DusterCar` | Renault Duster AWD | 1480 | 2250 | 122 | 3400 / 4000 | 50 L / 480 s |
| `G63Car` | Mercedes-AMG G63 | 2350 | 3250 | 134 | 5200 / 5500 | 96 L* / — |
| `ScorpioCar` | Mahindra Scorpio Classic | 1820 | 2550 | 115 | *(catalog only)* | *(uses CarController defaults)* |
| `ScorpioNCar` | Mahindra Scorpio N | 1880 | 2800 | 120 | *(catalog only)* | *(uses CarController defaults)* |
| `DefenderCar` | Land Rover Defender | 2100 | 3100 | 125 | *(catalog only)* | *(uses CarController defaults)* |
| `FortunerCar` | Toyota Fortuner 4x4 | 2180 | 2900 | 124 | *(catalog only)* | *(uses CarController defaults)* |
| `HiluxCar` | Toyota Hilux Adventure | 2220 | 3000 | 118 | *(catalog only)* | *(uses CarController defaults)* |
| `GypsyCar` | Suzuki Gypsy 4x4 | 1020 | 1850 | 112 | *(catalog only)* | *(uses CarController defaults)* |
| `JimnyCar` | Suzuki Jimny 4x4 | 1090 | 1950 | 114 | *(catalog only)* | *(uses CarController defaults)* |
| `RaptorCar` | Ford F-150 Raptor | 2450 | 3400 | 130 | *(catalog only)* | *(uses CarController defaults)* |
| `SafariCar` | Tata Safari | 1825 | 2600 | 118 | *(catalog only)* | *(uses CarController defaults)* |

## 7. Known Physics Issues
- `CarSpecSO` assets live in `Assets/_Project/Data/CarSpecs/` (not `Resources`), so `VehicleCatalog.LoadCarSpec()` returns `null` in Android builds (only `CarSpecFactory`-built assets in Editor work; runtime falls back to serialized prefab values).
- Only 6 of 15 vehicles have `CarSpecSO` assets; the other 9 rely on `VehicleCatalogBuilder` prefab overrides.
- `CarController.ApplyTorqueToAxles()` temporarily ignores `2H/4L` and `diffLock` per Brief #2 Phase 5 simplification.
- `TyreAndSurfaceSystem.SetSurfaceGripMultiplier` vs `SurfaceDetector.SetSurfaceGripMultiplier`: both call `car.SetSurfaceGripMultiplier()`, so whichever runs last in `FixedUpdate()` overwrites `_surfaceGripMultiplier`!


---

# 03. Systems & Features Status

| Feature | Status | Main Files | How It Works | Tunables | Known Issues |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Fuel & Jerrycan** | **WORKING** | `FuelSystem.cs`, `FuelPickup.cs` | Drains `Fuel01` proportional to `NormalizedRpm`; sets `CarController.SetFuelEmpty` at 0. `FuelPickup` refills on trigger. | `fullTankDurationSeconds = 420`, `startingFuel = 1` | `FuelSystem` does not read `CarSpecSO.fullTankDurationSeconds` in `Awake()` yet. |
| **Hill-Start & Wheel Chock** | **WORKING** | `HillStartAndChockSystem.cs` | Holds brake for `1.5 s` after releasing brake on slopes `>= 5 deg`. Spawns procedural stone chock behind downhill wheels; auto-removes on drive. | `holdDuration = 1.5`, `minSlopeAngle = 5`, `assistBrakeTorque = 3400`, `slopePromptAngle = 6.5` | Uses `PlayerPrefs.Save()` immediately on toggle. |
| **Tyre Pressure & Chains** | **PARTIAL** | `TyreAndSurfaceSystem.cs`, `VehicleSetupPanel.cs` | `15–40 PSI` + snow chains modify `WheelFrictionCurve` per `HimalayanSurface`. Chains lockable only when `< 2 km/h`. | `frontPressurePsi = 32`, `optimalTarmacPsi = 34`, `optimalOffRoadPsi = 20` | `SurfaceDetector` and `TyreAndSurfaceSystem` both call `car.SetSurfaceGripMultiplier()` and can overwrite each other. |
| **Brake Fade & Engine Overheat** | **WORKING** | `VehicleThermalSystem.cs` | Tracks 4 disc temps (`230–480 C` fade to `0.40x`) & engine temp (`115 C` warn, `125 C` power loss, `135 C` shutdown). Emits smoke & `CarEvents`. | `brakeHeatRate = 28`, `engineHeatRate = 3.2`, `continuousBrakingThresholdSec = 4.5` | `brakeSmokePrefab` procedural fallback creates particles at runtime. |
| **Use Lower Gear Hint** | **WORKING** | `VehicleThermalSystem.cs`, `DriveHudController.cs` | Fires `CarEvents.OnUseLowerGearHint(true)` when descending and braking continuously `> 4.5 s`. | `continuousBrakingThresholdSec = 4.5` | Text uses `LocalizationManager` (`HINT_LOWER_GEAR`). |
| **VehicleSetupPanel** | **WORKING** | `VehicleSetupPanel.cs` | Pause-overlay modal for adjusting Front/Rear PSI sliders, Snow Chains, Hill-Start Assist, and EN/HI language. | Inspector UI references | `4WD/DiffLock` controls hidden in Phase 5 simplification. |
| **DebugPanel** | **WORKING** | `DebugPanel.cs` | `#if UNITY_EDITOR || DEVELOPMENT_BUILD` `OnGUI` drawer (`DEBUG` button top-left): heat brakes/engine, cool, chock, chains, PSI, EN/HI, refuel, weather, puncture/breakdown test. | `showPanel`, `windowRect` | Only has placeholder puncture/breakdown event triggers (no full damage system). |
| **DriveHudController** | **WORKING** | `DriveHudController.cs` | Displays speed, gear, RPM, fuel, thermal bars, altitude/slope/roll, progress/timer, settings drawer (steering side, sensitivity, quality). | Inspector TMP/Button refs | `HaldwaniNainital` & `HillDrive` still use older HUD prefab layout (`H-BRAKE`, steering left). |
| **Checkpoints & Climb Timer** | **WORKING** | `RouteProgressManager.cs` | Tracks spline distance `s`, saves checkpoint respawn poses, runs climb timer, persists best climb seconds per scene. | `HillDrive_BestClimbSeconds_<Scene>` | — |
| **Weather Presets** | **WORKING** | `WeatherAndAtmosphereController.cs` | Cycles Dawn / Day / Mist / Sunset / Rain / Snow; adjusts directional light, fog, skybox, precipitation particles, and auto-headlights. | Preset structs in Inspector | — |
| **Headlights / Brake / Horn** | **WORKING** | `CarLightsController.cs`, `CarEffectsController.cs` | Toggleable headlights (`L` / auto in low light), brake & reverse lights, spatial horn (`Horn_Pahadi.wav`) firing `OnPlayerHornHonked`. | `CarLightsController` / `CarEffectsController` | — |
| **Car Selection & Paint** | **WORKING** | `MainMenuController.cs`, `CarCustomizationApplier.cs` | 15 vehicles selectable via async 4-slot LRU turntable pool in `MainMenu`; paint palette (`MaterialPropertyBlock`) persisted in `PlayerPrefs`. | `PaintPalette` (5 colors), `maxPooledPreviews = 4` | Paint selector UI is not exposed in current `MainMenu` drawer (defaults to saved index `0`). |
| **Localization (EN / HI)** | **PARTIAL** | `LocalizationManager.cs` | 23-key EN/HI dictionary (`PlayerPrefs` `HillDrive_Language`). | `Strings` dictionary | Covers `VehicleSetupPanel`, `DebugPanel`, and Stage A hints; MainMenu & DriveHud labels are English-only. |
| **Camera (Chase / Hood / FPV)** | **WORKING** | `CameraManager.cs`, `ChaseCameraController.cs`, `FixedAnchorCameraRig.cs` | Cycles Chase (with touch orbit + terrain probe), Hood, and Cockpit/FPV rigs. | `localOffset = (0, 2.35, -5.6)`, `baseFov = 60`, `maxFov = 74` | `CockpitDashboardAnimator` needles/wheels are procedural placeholders. |
| **Water Wading & River Stall** | **WORKING** | `WaterWadingHandler.cs`, `WaterCrossingVolume.cs` | Measures wheel depth, applies drag (`480`) & lateral flow (`2200 N`), stalls engine if `depth > 0.60 m` for `> 0.65 s`. | `wadeDepthThreshold = 0.60`, `deepWaterStallDelay = 0.65` | — |
| **Damage / Puncture / Breakdown** | **PLACEHOLDER** | `CarEvents.cs`, `DebugPanel.cs` | Event hooks (`OnTyrePunctured`, `OnVehicleDamaged`, `OnVehicleBreakdown`) and DebugPanel test buttons exist. | None | No gameplay damage/puncture simulation or repair mechanic implemented yet. |


---

# 04. World & Maps

## 1. Map Comparison
| Map Scene | Route Length | Terrain / Height | Generation Method | Status |
| :--- | :---: | :--- | :--- | :--- |
| **`UttarakhandRoute.unity`** (Focus) | **7.40 km (`7,404 m`)** | Procedural Himalayan 3-ridge terrain (`38 m` start to `440 m` summit) | `UttarakhandRouteGenerator.cs` (`HillDrive/9. Build Uttarakhand Route Map`) | **WORKING** (main map) |
| **`HaldwaniNainital.unity`** | `~2.6 km` | Steep mountain gorge terrain (`HaldwaniNainitalTerrain`) + `NainiLake_Water` | `HaldwaniNainitalGenerator.cs` | **WORKING** (repaired spawn/cam; older HUD) |
| **`HillDrive.unity`** | `~4.6 km` | Original foothills terrain (`HimalayanTerrain`) | `HimalayanTerrainGenerator.cs` + `MountainRoadGenerator.cs` | **WORKING** (repaired spawn/cam; older HUD) |

## 2. `UttarakhandRoute.unity` Details
- **Road Generation:** `RoadSpline` (`UnityEngine.Splines.SplineContainer`) with 83+ knots across 3 ridges, 2 valleys, and 2 straightaways, grade-clamped via `ClampSplineGradeTangents(..., 0.142f)`.
- **Road Width & Materials:** Variable width (`BaseSingleLaneWidth = 3.5 m`, `HairpinWidth = 5.2 m`, `PassingBayWidth = 5.5 m`), 3 submeshes (`Mat_WornAsphalt`, `Mat_PatchedAsphalt`, `Mat_GravelPothole`).
- **Road Edges (Brief #2 Phase 6):**
  - **~65% Sloped Shoulder:** `0.85 m` `MountainRoad_SoftShoulders` (`PhysicMaterial_SoftShoulder`) + gentle `0.65 m` skirt.
  - **~35% Sheer Vertical Cut:** `t in [0.14..0.25], [0.45..0.57], [0.76..0.88]` — zero shoulder on valley side, `-18 m` vertical cliff drop, and visually obvious orange-amber `MountainRoad_SheerCurbs` (`4,156` verts).
- **Barriers & Parapets:** ~35% patchy steel crash barriers + ~18% stone parapets.
- **Hazards & Roadside Life:**
  - `RiverCrossingBuilder.cs`: Valley 2 flowing river crossing (`WaterCrossingVolume`, `RiverWaterFlowAnimator`, boulders) + Valley 1 riverbed wash + 3 broken road patches (`RoadHazardZone`).
  - `RoadblocksBuilder.cs`: Visible landslide debris/boulders with bypass lanes.
  - `RoadsideLifeBuilder.cs`: Villages/houses, terraced fields, prayer flags, pine/deodar trees, and `RoadsideLivestock` (goats/cows).
- **Sky, Lighting & Post-Processing:** Real-time `Directional Light` + `WeatherAndAtmosphereController` skybox/fog presets + `QualityPresetController` (Mobile Balanced 60 FPS).
- **What Looks Realistic vs Flat:** Variable single-lane width, sheer-cut cliff curbs, river crossing, roadside shrines/prayer flags, and villages look strong; terrain steep cliff walls adjacent to the road still show stretched UV rock textures on vertical cuts.

## 3. Editor World Generation Tools
- `HillDrive/9. Build Uttarakhand Route Map` (`UttarakhandRouteGenerator.cs`) — rebuilds spline, terrain, road/shoulder/sheer-curb meshes, river crossing, roadblocks, roadside life, and HUD.
- `HillDrive/Optimize Menu Assets & Scene` (`MenuOptimizationUtility.cs`) — optimizes vehicle textures/models and `MainMenu.unity`.
- `HillDrive/Catalog/Build 15-Car Showcase and Gameplay Prefabs` (`VehicleCatalogBuilder.cs`) — regenerates all 15 `Resources/Vehicles/` & `Resources/Prefabs/Showcase/` prefabs.
- `HillDrive/Traffic/Build All Textured Traffic Prefabs` (`TrafficPrefabsBuilder.cs`) — regenerates all 17 `Traffic_*.prefab` assets.


---

# 05 — AI Traffic & Roadside Obstacles

**Status Summary:**
- **Legacy Single-Lane Traffic (`SingleLaneTrafficManager` + `SingleLaneTrafficCar`):** `PARTIAL / BROKEN` — Currently active in `UttarakhandRoute.unity`, but suffers from non-physics `transform.SetPositionAndRotation()` movement in `Update()`, world-space `SphereCastAll` detection failures on sharp hairpins, and deadlock/jitter issues.
- **Legacy Oncoming Traffic (`OncomingTrafficCar`):** `PARTIAL` — Simpler spline-follower script used/available for basic oncoming spawns (`HaldwaniNainital` / early scenes).
- **New Kinematic Traffic Architecture (R1 + R2):** `PARTIAL` — R1 (`RoadData.cs`, 57 passing bays) and R2 (`KinematicTrafficAgent.cs`, verified at `0.000m` spline deviation across 148 checkpoints) are implemented and tested; **R3–R5** (oncoming detection, braking, honking, yield negotiation, bay reversing/tucking, and `EncounterDirector`) are **NOT IMPLEMENTED**.
- **Roadside Livestock (`RoadsideLivestock`):** `WORKING` — Pahadi cows and mountain goats idle on the narrow road, react to player approach or horn (`CarEffectsController.OnPlayerHornHonked`), and trot onto the shoulder.

---

## 1. Architecture Overview (Mid-Transition)

The project's AI traffic in `UttarakhandRoute.unity` is mid-way through a full architectural replacement (Phases R1–R5):

| System | Scripts | Status | Role |
| :--- | :--- | :--- | :--- |
| **Legacy Traffic Pool & State Machine** | `Assets/_Project/Scripts/Gameplay/Traffic/SingleLaneTrafficManager.cs`<br>`Assets/_Project/Scripts/Gameplay/Traffic/SingleLaneTrafficCar.cs`<br>`Assets/_Project/Scripts/Gameplay/Traffic/PassingBayRegistry.cs`<br>`Assets/_Project/Scripts/Gameplay/Traffic/IYieldDecisionPolicy.cs` | `PARTIAL / BROKEN` | Active in `UttarakhandRoute.unity` (`maxActiveVehicles = 8`, 70% oncoming / 30% same direction). |
| **Simple Oncoming Car** | `Assets/_Project/Scripts/Gameplay/OncomingTrafficCar.cs` | `PARTIAL` | Lightweight downhill spline mover with `SphereCast` brake check (`26m`) and horn trigger (`38m`). |
| **New Kinematic Traffic (R1–R2)** | `Assets/_Project/Scripts/Gameplay/Traffic/RoadData.cs`<br>`Assets/_Project/Scripts/Gameplay/Traffic/KinematicTrafficAgent.cs` | `PARTIAL` (R1+R2 done; R3–R5 pending) | Replacement architecture: pure spline-`s` kinematic agents using `Rigidbody.MovePosition` / `MoveRotation` + authored/auto-generated hillside passing bays. |
| **Removed Overhead UI** | `Assets/_Project/Scripts/Gameplay/Traffic/OverheadTrafficBillboard.cs` | `BROKEN / REMOVED` | `SingleLaneTrafficCar.Awake()` explicitly destroys any `OverheadTrafficBillboard` children (legacy floating text/billboard removed per user feedback). |
| **Roadside Livestock** | `Assets/_Project/Scripts/Environment/RoadsideLivestock.cs` | `WORKING` | Cows and goats blocking the road until honked at or waited out (`3.2s`). |

---

## 2. Legacy Traffic System (Currently Active in `UttarakhandRoute`)

### 2.1 Pooling & Spawning (`SingleLaneTrafficManager`)
- **File:** `Assets/_Project/Scripts/Gameplay/Traffic/SingleLaneTrafficManager.cs`
- **Pool Size & Policy:** `maxActiveVehicles = 8` (target 7–9 cars along the route), `oncomingProbability = 0.70f` (70% oncoming `travelDirection = -1`, 30% same direction `+1`), `defaultCruiseSpeedMs = 7.5f` (~27 km/h).
- **Streaming Bounds:**
  - Ahead spawn window: `minSpawnDistanceAhead = 65f` to `maxSpawnDistanceAhead = 150f`
  - Behind spawn window: `minSpawnDistanceBehind = 75f` to `maxSpawnDistanceBehind = 160f`
  - Despawn distance: `despawnDistance = 270f`
  - Check interval: `spawnCheckInterval = 3.0f`
- **Guaranteed Initial Encounter:** `StageGuaranteedInitialEncounter()` spawns an oncoming car early on the route so the player encounters traffic quickly.

### 2.2 State Machine (`SingleLaneTrafficCar`)
- **File:** `Assets/_Project/Scripts/Gameplay/Traffic/SingleLaneTrafficCar.cs` (803 lines)
- **States (`TrafficState` enum):**
  1. `Driving` — Cruises at `7.5 m/s` (`~27 km/h`), checks `IsPlayerLaterallyClear()` to hug the edge (`5.0 m/s`) if the player has already pulled aside, or calls `CheckObstacleAhead()` (`detectionDistance = 15.0f`, `stopDistanceBuffer = 9.0f`).
  2. `DetectOncoming` — Transitions to `BrakingAndStopping`.
  3. `BrakingAndStopping` — Decelerates at `brakeDeceleration = 12.0f m/s^2`.
  4. `HonkingAndWarning` — Plays mountain horn (`honkDuration = 1.4f`) and flashes headlight dippers via `MaterialPropertyBlock` (`_EmissionColor`).
  5. `DecidingYield` — Evaluates `IYieldDecisionPolicy` (`YieldPolicyFactory`).
  6. `ReversingToBay` — Reverses along spline at `reverseSpeedMs = 2.4f` (`~8.6 km/h`) while checking `CheckObstacleBehind()` (`rearCheckDistance = 7.5f`). Calls `NotifyYieldCascade()` if another AI car is behind it.
  7. `TuckingIntoBay` — Creeps at `1.8 m/s` while steering laterally (`passingBayTuckOffset = 1.45f` towards `_targetBay.hillsideDirection`, `max 4.0s`).
  8. `WaitingInBay` — Waits until `CheckPlayerHasPassed()` (`forwardDot < -2.5f` or `lateralDist >= 1.9f`) or `5.5s` anti-deadlock timeout (`_stateTimer >= 5.5f`).
  9. `ResumingDrive` — Steers back to centerline (`0f` lateral offset) at `70%` cruise speed.

### 2.3 Pluggable Yield Policies (`IYieldDecisionPolicy.cs`)
- **File:** `Assets/_Project/Scripts/Gameplay/Traffic/IYieldDecisionPolicy.cs`
- **Enum `YieldRuleType`:**
  - `AiAlwaysYields = 0` (Default in `SingleLaneTrafficManager` & `SingleLaneTrafficCar`)
  - `DownhillYieldsToUphill = 1` (`MountainRightOfWayPolicy`: yields if `splineGrade * TravelDirection < -2.0f`)
  - `UphillYieldsToDownhill = 2` (Defined in enum, falls through to `AiAlwaysYieldsPolicy` in `YieldPolicyFactory`)
  - `SmallerYieldsToLarger = 3` (Defined in enum, falls through to `AiAlwaysYieldsPolicy` in `YieldPolicyFactory`)
  - `CloserToBayYields = 4` (Mapped to `MountainRightOfWayPolicy` in `YieldPolicyFactory`)

### 2.4 Why the Legacy System Fails (Root-Cause Diagnosis)
1. **Non-physics `Update()` teleportation:** `AlignTransformToSpline()` updates `transform` directly in `Update()` rather than `Rigidbody.MovePosition()` / `MoveRotation()` in `FixedUpdate()`, even though `Awake()` sets `rb.isKinematic = true` and `RigidbodyInterpolation.Interpolate`. This causes physics/visual desync and rough collisions with the player's dynamic `CarController`.
2. **World-space `SphereCastAll` blind spots on hairpins:** `CheckObstacleAhead()` casts in `transform.forward` (world space), which shoots off the road on tight Himalayan switchbacks instead of following spline distance `s`.
3. **Hardcoded `5.5s` bay wait timeout:** In `UpdateWaitingInBay()`, if the player is still negotiating a tight corner after `5.5s`, the AI car pulls back out into the single lane, causing head-on deadlocks.
4. **Bay interval mismatch:** `PassingBayRegistry` generates bays every `190f` m (`bayStartOffsetMeters = 20f`, `bayEndOffsetMeters = 65f`, `bayWidth = 5.5f`), which can leave long stretches without a nearby reverse bay.
5. **Ground-snapping raycast fragility:** `AlignTransformToSpline()` uses `RaycastAll` to snap to terrain/road meshes, which historically caused floating wheels or vehicle clipping on steep grades.

---

## 3. New Kinematic Traffic Architecture (Phases R1–R2 Complete)

To replace the legacy system cleanly, Phases R1 and R2 were implemented under `Assets/_Project/Scripts/Gameplay/Traffic/`:

### 3.1 Phase R1: `RoadData` (`WORKING`)
- **File:** `Assets/_Project/Scripts/Gameplay/Traffic/RoadData.cs`
- **Spline Helpers:** Evaluates world position, tangent, right vector, and curvature along spline distance `s` (`0` to `7,404 m` on `UttarakhandRoute`).
- **Passing Bays:**
  - Stores a list of `PassingBay` structs (`sStart`, `sEnd`, `side` = hill side, `width`, `maxVehicleClass`, and authored tuck waypoints into/out of the bay pocket).
  - Auto-generates bays at `80–150 m` spacing if none are authored.
  - **Verified in `UttarakhandRoute.unity`:** **57 passing bays** along the `7,404 m` spline, spacing `91.7 m–165.7 m`, **57/57 verified on the hillside** (never on the valley drop side).
  - Includes Editor Gizmos drawing passing bays, `50 m` `s`-ticks, and AI state labels.

### 3.2 Phase R2: `KinematicTrafficAgent` (`WORKING` for spline motion)
- **File:** `Assets/_Project/Scripts/Gameplay/Traffic/KinematicTrafficAgent.cs`
- **Core Design:**
  - Pure kinematic spline follower (`Rigidbody.isKinematic = true`, moved via `MovePosition` / `MoveRotation` in `FixedUpdate()`).
  - No `WheelCollider`s or physics steering; position is `(s, lateralOffset)`.
  - Visual wheel spin + light fake suspension pitch/roll.
  - Physical colliders retained so the player can scrape or collide with AI vehicles.
- **Verification:** Tested across **148 checkpoints** along the `UttarakhandRoute` spline with **`0.000 m` deviation**.

### 3.3 Pending Phases (R3–R5 — `NOT IMPLEMENTED`)
- **R3:** Spline-`s` oncoming detection (`DetectOncoming`), smooth braking (`BrakeStop`), horn + HUD indicator (`Honk`).
- **R4:** Yield negotiation (`Negotiate`), reversing along `s` (`ReverseToBay`), tucking into `RoadData` hillside bay waypoints (`TuckInBay`), waiting (`WaitInBay`), and exiting (`ResumeCruise`).
- **R5:** `EncounterDirector` (replacing `SingleLaneTrafficManager`) to manage 7–9 active kinematic agents across the route, hook up all imported traffic vehicle prefabs cleanly, and retire `SingleLaneTrafficManager` / `SingleLaneTrafficCar`.

---

## 4. Roadside Livestock (`RoadsideLivestock`)

- **File:** `Assets/_Project/Scripts/Environment/RoadsideLivestock.cs` (309 lines)
- **Types:** `LivestockType.PahadiCow`, `LivestockType.MountainGoat`
- **States:** `IdleOnRoad` -> `Alert` -> `TrottingToShoulder` -> `GrazingOnShoulder`
- **Behavior:**
  - Subscribes to `CarEffectsController.OnPlayerHornHonked` (`hornDetectRadius = 45f` m).
  - Also reacts if the player approaches within `approachDetectRadius = 22f` m and waits `patienceWaitDelay = 3.2f` seconds without honking.
  - Plays `mooBleatClip` (`mooVolume = 0.85f`, 3D spatial `minDistance = 3f`, `maxDistance = 60f`) and trots off the road (`trotSpeed = 2.6f m/s`, `turnSpeed = 160f deg/s`, `escapeOffset = (3.6, 0, 1.2)`).
  - Animates `headTransform`, `bodyTransform`, and `legTransforms` procedurally.


---

# 06 — UI, Input, Audio & Camera Systems

**Status Summary:**
- **Main Menu (`MainMenuController`):** `WORKING` — Fast, mobile-optimized 3D vehicle turntable with LRU preview pool (`0.12 ms` pooled switch), Route Selection Drawer, and Settings Drawer.
- **Driving HUD (`DriveHudController`):** `WORKING` on `UttarakhandRoute.unity` (revamped layout); `PARTIAL` on `HaldwaniNainital.unity` and `HillDrive.unity` (still using older HUD layout).
- **Stage A Setup Panel (`VehicleSetupPanel`):** `WORKING` — Bilingual EN/HI modal when stationary (`SpeedKmh <= 2.0f`) for tyre PSI, snow chains, hill-start assist, wheel chock, and 4WD/HDC.
- **Input (`CarInputProvider`, `TouchSteeringWheel`, `HoldButton`):** `WORKING` — Multi-touch Wheel / Tilt / Arrow Buttons + Editor keyboard controls (`WASD` / Arrows / `Space` / `R` / `C` / `L` / `V`).
- **Audio (`Assets/_Project/Audio/`, `CarEffectsController`, `HimalayanAmbienceController`):** `PLACEHOLDER / WORKING` — Functional 3D/2D audio pipeline, but most `.wav` clips are synthesized/placeholder loops.
- **Camera (`CameraManager`, `ChaseCameraController`, `FixedAnchorCameraRig`):** `WORKING` — Modular `ICarCameraRig` switcher (Chase, Hood, Cockpit/FPV) with touch orbit support (`TouchOrbitZone`).

---

## 1. Main Menu UI (`MainMenuController`)

- **File:** `Assets/_Project/Scripts/UI/MainMenuController.cs` (484 lines)
- **Scene:** `Assets/_Project/Scenes/MainMenu.unity`
- **Features:**
  - **Left-side 3D Turntable:** `previewTurntable` rotates lightweight preview-only prefabs (no `Rigidbody`, `WheelCollider`, or gameplay scripts).
  - **LRU Preview Pool:** `maxPooledPreviews = 4` (`_previewPool` Dictionary + `_lruOrder` List) avoids `Instantiate`/`Destroy` hitches on repeat vehicle switches.
  - **Preloaded Spec Cache:** `PreloadCarSpecs()` loads `CarSpecSO` into `_cachedCarSpecs` once in `Awake()`.
  - **Menu Render Scale:** `mobileMenuRenderScale = 0.80f` applied to URP render scale while in `MainMenu`.
  - **Right-side Vertical Menu:** `Start Expedition`, `Select Route`, `Settings`, `Quit`.
  - **Route Selection Drawer:** `Play Uttarakhand`, `Play Nainital`, `Play Foothills`, displaying best climb times from `PlayerPrefs`.
  - **Settings Drawer:** Steering side toggle (`HillDrive_SteeringSide`: `0 = Right`, `1 = Left`), Quality preset toggle (`HillDrive_QualityPreset`).
  - **Canvas Split:** `MainMenuStaticCanvas` + `MainMenuCanvas` separated to avoid full-canvas layout rebuilds.
  - **Dev-Only Perf Overlay:** `#if DEVELOPMENT_BUILD || UNITY_EDITOR` `PERF: ON/OFF` `OnGUI` toggle showing FPS, last switch `ms`, and GC KB.

---

## 2. Driving HUD & Setup Panel

### 2.1 `DriveHudController`
- **File:** `Assets/_Project/Scripts/UI/DriveHudController.cs` (675 lines)
- **Design:** Zero-GC string/bar updates (caches previous values before setting `.text` / `.fillAmount`).
- **Telemetry Readouts:**
  - Speed (`km/h`), Gear (`R`, `N`, `1`–`6`), RPM bar & text, Fuel bar & text, Progress bar & climb timer (`mm:ss`), Banner alerts, Inclinometer (pitch/roll), Curve Warning (`curveWarningRoot`), Water Wading depth (`waterWadingRoot`), Thermal readout (`thermalReadoutText` + `brakeWarningIcon`).
- **Primary HUD Buttons:** `resetButton`, `cameraButton` (cycles Chase/Hood/FPV), `menuButton` (opens Settings Drawer), `setupButton` (opens `VehicleSetupPanel`).
- **Settings Drawer Controls:** Steer mode (`Wheel` / `Tilt` / `Buttons`), Steer side (`Right` / `Left`), Sensitivity slider, Low-Range `4H`/`4L`, Lights, Weather cycle, Map toggle, Audio mute, Quality preset, Main Menu.
- **Summit Finish Modal:** `summitModalRoot` displays finish summary, `Replay`, and `Next Map`.
- **Scene Parity Issue:**
  - `UttarakhandRoute.unity`: Uses the revamped HUD (`SteeringSideRoot` 415px on right, left pedals, dedicated `R` button, no 4WD/DiffLock UI clutter).
  - `HaldwaniNainital.unity` & `HillDrive.unity`: Still have the older HUD layout (`H-BRAKE`, steering on left).

### 2.2 `VehicleSetupPanel` (Stage A3)
- **File:** `Assets/_Project/Scripts/UI/VehicleSetupPanel.cs` (273 lines)
- **Access Guard:** `OpenPanel()` requires `car.SpeedKmh <= 2.0f`.
- **Controls:** Front/Rear PSI sliders, Snow Chains toggle, Hill-Start Assist toggle, Wheel Chock place/remove, `4WD` mode, `DiffLock`, `HDC`.
- **Localization:** Subscribes to `LocalizationManager.OnLanguageChanged` for live EN/HI switching.

### 2.3 `CliffEdgeHudUI`
- **File:** `Assets/_Project/Scripts/UI/CliffEdgeHudUI.cs` — Displays cliff-edge proximity warning when `RoadHazardZone` detects the vehicle near a drop-off.

---

## 3. Input System (`CarInputProvider`, `TouchSteeringWheel`, `HoldButton`)

- **Files:**
  - `Assets/_Project/Scripts/Input/CarInputProvider.cs` (327 lines)
  - `Assets/_Project/Scripts/UI/TouchSteeringWheel.cs` (99 lines)
  - `Assets/_Project/Scripts/UI/HoldButton.cs`
- **Steering Modes (`SteeringControlMode`):**
  1. `Wheel` (`TouchSteeringWheel`): Multi-touch safe (`_activePointerId`), `maxWheelAngle = 220f`, `returnSpeed = 6f`, `dragSensitivity = 0.80f`, progressive center curve `responseExponent = 1.55f`.
  2. `Tilt` (Accelerometer): `tiltSensitivity = 1.45f`, `tiltDeadzone = 0.06f`.
  3. `Buttons` (Left/Right `HoldButton`): `buttonSteerRate = 4.5f`.
- **Layout Swapping:** `ApplySteeringSideLayout()` reads `HillDrive_SteeringSide` (`0 = Right` default at `(-260, 240)` and pedals at `(260, 240)`; `1 = Left` swaps anchors).
- **Pedal & Utility `HoldButton`s:** `gasButton`, `brakeButton`, `reverseButton`, `handbrakeButton`, `hornButton`.
- **Editor Keyboard Bindings:** Uses Unity's new Input System (`#if ENABLE_INPUT_SYSTEM`): `WASD`/Arrows for drive/steer, `Space` handbrake, `R` reset, `C` camera, `L` lights, `V` horn/other.

---

## 4. Audio Pipeline & Clips

### 4.1 Vehicle Audio (`CarEffectsController`)
- **File:** `Assets/_Project/Scripts/Vehicle/CarEffectsController.cs` (163 lines)
- **AudioSources:** `engineAudio`, `skidAudio`, `dirtAudio`, `hornAudio`, `impactAudio`, `ignitionAudio`.
- **Engine Pitch/Volume:** `minEnginePitch = 0.72f` to `maxEnginePitch = 2.05f`, `minEngineVolume = 0.45f` to `maxEngineVolume = 0.88f`.
- **Ignition:** `TriggerIgnitionOnFirstThrottle()` plays `ignitionClip` once when `ThrottleNormalized > 0.05f`.
- **Horn:** `PlayHorn()` triggers static event `OnPlayerHornHonked` (listened to by `RoadsideLivestock`).
- **Impact SFX:** `OnCollisionEnter()` triggers if `relativeVelocity.magnitude >= 3.5f` (`impactCooldown = 0.35f`, pitch `0.88–1.12`).

### 4.2 Audio Clips Inventory (`Assets/_Project/Audio/`)
All 15 `.wav` clips in `Assets/_Project/Audio/` are functional placeholders/synthesized assets:

| Clip File | Size (Bytes) | Used By | Status |
| :--- | :---: | :--- | :--- |
| `Birds_Himalayan_Loop.wav` | 176,444 | `HimalayanAmbienceController` | `PLACEHOLDER` |
| `Cliff_Edge_Warning_Beep.wav` | 15,480 | `CliffEdgeHudUI` / Hazard | `PLACEHOLDER` |
| `Dirt_Gravel_Placeholder.wav` | 66,194 | `CarEffectsController` (`dirtAudio`) | `PLACEHOLDER` |
| `Engine_Ignition_Start.wav` | 110,294 | `CarEffectsController` (`ignitionClip`) | `PLACEHOLDER` |
| `Engine_Loop_Placeholder.wav` | 88,244 | `CarEffectsController` (`engineAudio`) | `PLACEHOLDER` |
| `Engine_Water_Stall.wav` | 44,144 | `WaterWadingHandler` | `PLACEHOLDER` |
| `Horn_Pahadi.wav` | 28,708 | `CarEffectsController` / AI Traffic | `PLACEHOLDER` |
| `Impact_Thud.wav` | 15,480 | `CarEffectsController` (`impactAudio`) | `PLACEHOLDER` |
| `Livestock_Moo_Bleat.wav` | 39,734 | `RoadsideLivestock` | `PLACEHOLDER` |
| `River_Distant_Rumble.wav` | 132,344 | `HimalayanAmbienceController` / River | `PLACEHOLDER` |
| `Shoulder_Gravel_Loop.wav` | 66,194 | `SurfaceDetector` / Gravel | `PLACEHOLDER` |
| `Tire_Skid_Placeholder.wav` | 66,194 | `CarEffectsController` (`skidAudio`) | `PLACEHOLDER` |
| `Water_Splash.wav` | 52,964 | `WaterWadingHandler` | `PLACEHOLDER` |
| `Water_Wading_Loop.wav` | 88,244 | `WaterWadingHandler` | `PLACEHOLDER` |
| `Wind_Mountain_Loop.wav` | 132,344 | `HimalayanAmbienceController` | `PLACEHOLDER` |

*(Unused starter audio exists in `Assets/SourceFiles/SoundFX/` — e.g., `Music_Ethereal.ogg`, `Music_Exciting.ogg`, `Music_Suspenseful.ogg`, and `TimmyRobot/Sfx/`.)*

---

## 5. Camera System

- **Files:**
  - `Assets/_Project/Scripts/Camera/CameraManager.cs` (87 lines)
  - `Assets/_Project/Scripts/Camera/ChaseCameraController.cs`
  - `Assets/_Project/Scripts/Camera/FixedAnchorCameraRig.cs` (59 lines)
  - `Assets/_Project/Scripts/Camera/TouchOrbitZone.cs`
- **Architecture:**
  - `CameraManager` holds `CameraModeEntry[] modes` (`displayName` + `MonoBehaviour rigBehaviour` implementing `ICarCameraRig`).
  - Disables individual rig `MonoBehaviour`s (`mb.enabled = false`) and ticks only the active `_activeRig.TickCamera(Time.deltaTime)` inside `CameraManager.LateUpdate()`.
  - `CycleCamera()` cycles through Chase -> Hood -> Cockpit/FPV.
- **FixedAnchorCameraRig (Hood & Cockpit/FPV):**
  - Default `localAnchorOffset = (0, 1.48, 0.55)`, `localEulerOffset = (4, 0, 0)`, `baseFov = 65f`, `maxFov = 78f` at `100 km/h`, `positionSmooth = 35f`, `rotationSmooth = 24f`.
  - Paired with `CockpitDashboardAnimator.cs` (`maxVisualSpinDegrees = 180f`, `needleMaxSpeedKmh = 110f` rotating from `115°` to `-115°`) for live interior steering wheel and speedometer needle animation in FPV.
- **Touch Orbit:** `TouchOrbitZone.cs` allows dragging on the screen to orbit the chase camera.


---

# 07 — Data, Save System & Build Pipeline

**Status Summary:**
- **Vehicle Catalog (`VehicleCatalog`):** `WORKING` — 15 playable vehicles (`Vehicles[]` static array) with `ResourcePath` and `ShowcasePath`.
- **`CarSpecSO` Loading (`VehicleCatalog.LoadCarSpec`):** `BROKEN` in Android APK builds — Assets live in `Assets/_Project/Data/CarSpecs/` (only 6 of 15 exist), not `Assets/Resources/CarSpecs/`, so `Resources.Load<CarSpecSO>()` returns `null` at runtime outside the Editor (`#if UNITY_EDITOR` `AssetDatabase` fallback).
- **Save System (`PlayerPrefs`):** `WORKING` — 17 `HillDrive_*` keys persisted locally.
- **Android Build Pipeline:** `WORKING` — Unity `6000.6.11f1`, IL2CPP / ARM64 (`AndroidTargetArchitectures: 2`), Min SDK `26`, `Builds/Android/HillDrive_Uttarakhand.apk` (`291,857,470` bytes / ~278 MB).

---

## 1. Vehicle Data & ScriptableObjects

### 1.1 `VehicleCatalog` (`Assets/_Project/Scripts/Vehicle/VehicleCatalog.cs`)
- Static catalog of **15 playable vehicles** (`Vehicles[]`), each defining `Id`, `DisplayName`, `Tagline`, `ResourcePath` (`Vehicles/<Id>`), `ShowcasePath` (`Prefabs/Showcase/Showcase_<Id>`), `MaxMotorTorque`, `MaxSpeedKmh`, `MassKg`, and `DefaultAllWheelDrive`.
- Examples observed: `TharCar` (2400 Nm, 1750 kg), `BoleroCar` (2750 Nm, 1880 kg), `ScorpioCar` (2550 Nm, 1820 kg), `ScorpioNCar` (2800 Nm, 1880 kg), `WranglerCar` (2650 Nm, 1820 kg), `DefenderCar` (3100 Nm, 2100 kg), `G63Car` (3250 Nm, 2350 kg), `AltoCar` (1250 Nm, 780 kg, FWD/2WD default).

### 1.2 `CarSpecSO` Assets (`Assets/_Project/Data/CarSpecs/`)
- Only **6** `CarSpecSO` `.asset` files exist in `Assets/_Project/Data/CarSpecs/`:
  - `CarSpec_Alto.asset`
  - `CarSpec_Bolero.asset`
  - `CarSpec_Duster.asset`
  - `CarSpec_G63.asset`
  - `CarSpec_Thar.asset`
  - `CarSpec_Wrangler.asset`
- **Critical Runtime Gap (`VehicleCatalog.LoadCarSpec` lines 215–227):**
  ```csharp
  string shortId = carId.Replace("Car", "");
  string assetPath = $"CarSpecs/CarSpec_{shortId}";
  var spec = UnityEngine.Resources.Load<CarSpecSO>(assetPath);
  #if UNITY_EDITOR
  if (spec == null)
      spec = UnityEditor.AssetDatabase.LoadAssetAtPath<CarSpecSO>($"Assets/_Project/Data/CarSpecs/CarSpec_{shortId}.asset");
  #endif
  ```
  Because `CarSpec_*.asset` files are stored in `Assets/_Project/Data/CarSpecs/` instead of `Assets/Resources/CarSpecs/`, `Resources.Load<CarSpecSO>` returns `null` in Android APK builds (only Editor Play Mode works for those 6).

---

## 2. Save System (`PlayerPrefs`)

All persistence uses Unity `PlayerPrefs` (no JSON/binary save file or cloud sync):

| Key | Type | Purpose / Owner |
| :--- | :---: | :--- |
| `HillDrive_VehicleIndex` | `int` | Selected vehicle index in `VehicleCatalog` |
| `HillDrive_SteeringSide` | `int` | `0 = Right` (default), `1 = Left` (`MainMenuController` / `CarInputProvider`) |
| `HillDrive_SteeringControlMode` | `int` | `0 = Wheel`, `1 = Tilt`, `2 = Buttons` (`CarInputProvider`) |
| `HillDrive_UseTiltSteer` | `int` | Legacy tilt toggle (`CarInputProvider`) |
| `HillDrive_SteerSens` | `float` | Steering sensitivity multiplier (`CarInputProvider` / `DriveHudController`) |
| `HillDrive_QualityPreset` | `int` | Graphics quality preset index (`QualityPresetController` / `MainMenuController`) |
| `HillDrive_BestClimbSeconds_UttarakhandRoute` | `float` | Best summit time for `UttarakhandRoute` |
| `HillDrive_BestClimbSeconds_HaldwaniNainital` | `float` | Best summit time for `HaldwaniNainital` |
| `HillDrive_BestClimbSeconds_HillDrive` | `float` | Best summit time for `HillDrive` |
| `HillDrive_BestClimbSeconds` | `float` | Legacy fallback best climb time |
| `HillDrive_Language` | `int` | `0 = English`, `1 = Hindi` (`LocalizationManager`) |
| `HillDrive_HillStartAssist` | `int` | Hill-Start Assist enabled (`HillStartAndChockSystem`) |
| `HillDrive_TyrePsiFront` | `float` | Front tyre PSI (`TyreAndSurfaceSystem` / `VehicleSetupPanel`) |
| `HillDrive_TyrePsiRear` | `float` | Rear tyre PSI (`TyreAndSurfaceSystem` / `VehicleSetupPanel`) |
| `HillDrive_ChainsEquipped` | `int` | Snow chains equipped (`TyreAndSurfaceSystem`) |
| `HillDrive_PaintIndex` | `int` | Selected vehicle paint index (`CarCustomizationApplier`) |
| `HillDrive_DriveIndex` | `int` | Selected drivetrain/customization index (`CarCustomizationApplier`) |

---

## 3. Build Settings & Android Player Configuration

Observed from `ProjectSettings/ProjectVersion.txt`, `ProjectSettings/EditorBuildSettings.asset`, and `ProjectSettings/ProjectSettings.asset`:

- **Unity Version:** `6000.6.11f1 (34837772f4f8)`
- **Company / Product:** `Digitastic` / `HillDrive`
- **Version:** `bundleVersion: 4.0.1`, `AndroidBundleVersionCode: 1`
- **Color Space:** Linear (`m_ActiveColorSpace: 1`)
- **Orientation:** Auto-Rotation Landscape (`defaultScreenOrientation: 4`)
- **Android Min SDK:** API `26` (`AndroidMinSdkVersion: 26`)
- **Android Target SDK:** `0` (Automatic / highest installed)
- **Android Architecture:** ARM64 (`AndroidTargetArchitectures: 2`)
- **Enabled Build Scenes (4):**
  - `0`: `Assets/_Project/Scenes/MainMenu.unity`
  - `1`: `Assets/_Project/Scenes/UttarakhandRoute.unity`
  - `2`: `Assets/_Project/Scenes/HaldwaniNainital.unity`
  - `3`: `Assets/_Project/Scenes/HillDrive.unity`

---

## 4. Build Size & Asset Breakdown

Observed from `Library/BuildHistory/20261129-195634Z-e0ac48a4/ContentSizeSummary.txt` and `Builds/Android/HillDrive_Uttarakhand.apk`:

- **Latest APK:** `Builds/Android/HillDrive_Uttarakhand.apk` — **`291,857,470` bytes (~278 MB)**
- **Uncompressed Content Size Summary (`482.2 mb` total):**
  - **Mesh:** `343.0 mb` (71.1% — largest single asset: `creta_hp.fbx` at `86.5 mb`)
  - **Texture2D:** `63.3 mb`
  - **Cubemap:** `48.5 mb`
  - **Shader:** `6.4 mb`
  - **TerrainData:** `5.1 mb`
  - **Remaining (Audio, Prefabs, Materials, Scripts):** ~`15.9 mb`


---

# 08 — Performance & Mobile Optimization

**Status Summary:**
- **Main Menu Performance:** `WORKING` — Heavily optimized (`MenuAwake` reduced from `748.45 ms` to `157.53 ms`, pooled car switch `0.12 ms` with `0 KB` GC, `61 FPS`).
- **Gameplay Mobile Optimizations (`AndroidMobileOptimizer`, `QualityPresetController`):** `WORKING` — ASTC_6x6 texture compression (`375` textures capped to `1024px`), `High` mesh compression on `18` vehicle models, GPU instancing, 3 quality presets.
- **Mesh/Memory Footprint:** `PARTIAL` — Total uncompressed content size is `482.2 mb` (`343.0 mb` Mesh alone, with `creta_hp.fbx` at `86.5 mb`), driving APK size to `~278 MB`.

---

## 1. Main Menu Optimization Benchmarks (Measured)

Measured in Play Mode around `MainMenuController.cs` + `MenuOptimizationUtility.cs`:

| Metric | Baseline (Before) | Optimized (After) | Notes |
| :--- | :---: | :---: | :--- |
| **`MenuAwake` Time** | `748.45 ms` | `157.53 ms` | Preloaded `CarSpecSO` dict, `mobileMenuRenderScale = 0.80f` |
| **`MonoHeap` Size** | `140,016 KB` | `88,328 KB` | Preview-only prefabs (no physics/audio/scripts) |
| **Car Switch Time** | `547.29 ms` (`HiluxCar`), `802.00 ms` (`ScorpioCar`), `929.99 ms` (`FortunerCar`) | `0.12 ms` (pooled) | LRU pool (`maxPooledPreviews = 4`) eliminates `Instantiate`/`Destroy` |
| **Switch GC Alloc** | `1,992 KB` (`HiluxCar`) | `0 KB` (pooled) | Zero-alloc switch for cached vehicles |
| **Menu FPS** | Uncapped / hitching | `61 FPS` | Target `60 FPS`, fake `MenuBlobShadow` quad, split `MainMenuStaticCanvas` + `MainMenuCanvas` |

---

## 2. Quality Presets & Mobile Rendering (`QualityPresetController`, `AndroidMobileOptimizer`)

### 2.1 `QualityPresetController` (`Assets/_Project/Scripts/Environment/QualityPresetController.cs`)
Three runtime presets (`MobileQualityPreset` enum):
1. **`BatterySaver30` (`LOW (30 FPS)`):**
   - `targetFrameRate = 30`, `vSyncCount = 0`
   - URP `shadowDistance = 35f`, `renderScale = 0.80f`
   - Terrain: `heightmapPixelError = 9f`, `treeDistance = 220f`, `treeBillboardDistance = 100f`, `detailObjectDistance = 50f`, `basemapDistance = 380f`
2. **`Balanced60` (`BALANCED (60 FPS)` — default):**
   - `targetFrameRate = 60`, `vSyncCount = 0`
   - URP `shadowDistance = 55f`, `renderScale = 0.90f`
3. **`HighFidelity60` (`HIGH (60 FPS)`):**
   - `targetFrameRate = 60`

*(Note: `QualityPresetController` reads/writes `HillDrive_MobileQualityPreset`, whereas `MainMenuController` uses `HillDrive_QualityPreset` — the two keys are currently out of sync.)*

### 2.2 `AndroidMobileOptimizer` (`Assets/_Project/Scripts/Editor/AndroidMobileOptimizer.cs`)
Editor pipeline (`HillDrive/5. Apply Android Mobile Optimizations`) applied:
- GPU Instancing enabled on materials in `Assets/_Project/Materials`.
- `375` textures capped to `1024px` with `ASTC_6x6` compression.
- `18` vehicle FBX models set to `High` mesh compression.
- Terrain tuning: `heightmapPixelError = 6.0f`, `treeDistance = 320f`, `treeBillboardDistance = 130f`, `detailObjectDistance = 75f`, `basemapDistance = 480f`.
- Physics fixed timestep locked at `0.02s` (`50 Hz`).

---

## 3. Object Pooling & Zero-GC Practices

- **Main Menu:** `MainMenuController` LRU pool (`maxPooledPreviews = 4`).
- **Traffic:** `SingleLaneTrafficManager` pools up to `maxActiveVehicles = 8` AI cars under `TrafficPool_Root`.
- **HUD:** `DriveHudController` caches previous telemetry values to avoid per-frame string allocations.

---

## 4. Top 10 Performance Risks (Ranked)

1. **High-Poly Vehicle Meshes (`343.0 mb` Mesh / `creta_hp.fbx` `86.5 mb`):** Un-decimated vehicle FBX models bloat RAM, GPU vertex throughput, and APK size (`278 MB`).
2. **Legacy Traffic `Update()` Raycasts & `FindAnyObjectByType`:** `SingleLaneTrafficCar` runs `RaycastAll` ground snapping + `SphereCastAll` every frame across 8 active AI cars.
3. **Runtime `FindAnyObjectByType` Fallbacks:** Multiple gameplay/UI scripts (`SingleLaneTrafficCar`, `SingleLaneTrafficManager`, `PassingBayRegistry`, `OncomingTrafficCar`, `VehicleSetupPanel`) call `FindAnyObjectByType` in `Awake`/`Start` or when references are null.
4. **64-bit `LayerCollisionMatrix` (`fff...`):** All physics layers collide with all layers in `DynamicsManager.asset`, increasing broadphase physics overhead.
5. **Terrain Tree & Detail Overdraw:** On mid-range Android GPUs, `treeDistance = 320f` and `detailObjectDistance = 75f` in `Balanced60` can still spike fragment/vertex time on dense slopes.
6. **Duplicate Grip Updates (`SurfaceDetector` + `TyreAndSurfaceSystem`):** Both run in `FixedUpdate()` and call `car.SetSurfaceGripMultiplier()`.
7. **Uncompressed Audio Clips (`.wav`):** All 15 clips in `Assets/_Project/Audio/` are `.wav`; mobile builds should ensure Vorbis/ADPCM compression is configured in import settings.
8. **Legacy HUD Overdraw on Secondary Maps:** `HaldwaniNainital.unity` and `HillDrive.unity` have not received the `MainMenu`/Uttarakhand UI cleanup.
9. **Cubemap Memory (`48.5 mb`):** High-res skybox/reflection cubemaps consume ~48.5 MB in `ContentSizeSummary.txt`.
10. **`WheelCollider` Sub-stepping at 50 Hz:** With `Fixed Timestep = 0.02`, physics spikes on low-end phones can hit `Maximum Allowed Timestep = 0.33333334` (up to 16 physics steps per frame).


---

# 09 — Known Issues, Tech Debt & Recommended Roadmap

---

## 1. Known Issues (Ranked by Priority)

### P0 — Critical / Gameplay-Blocking
1. **AI Traffic Mid-Transition (Legacy Broken, New R3–R5 Pending):**
   - `UttarakhandRoute.unity` still runs legacy `SingleLaneTrafficManager` + `SingleLaneTrafficCar`, which teleports via `transform.SetPositionAndRotation()` in `Update()`, uses world-space `SphereCastAll` (blind on hairpins), and has a `5.5s` bay-wait timeout causing head-on deadlocks.
   - New R1 (`RoadData.cs`, 57 bays) and R2 (`KinematicTrafficAgent.cs`, `0.000m` deviation) are built, but **R3–R5** (detection, braking, honk, yield negotiation, reversing/tucking, `EncounterDirector`) are **NOT IMPLEMENTED**.
2. **`CarSpecSO` Missing in Android APK Builds (`VehicleCatalog.LoadCarSpec`):**
   - `VehicleCatalog.cs` (lines 215–227) calls `Resources.Load<CarSpecSO>("CarSpecs/CarSpec_<id>")`, which returns `null` in builds because the 6 existing `.asset` files live in `Assets/_Project/Data/CarSpecs/` (only loaded via `#if UNITY_EDITOR AssetDatabase.LoadAssetAtPath`). Furthermore, 9 of the 15 vehicles have no `CarSpecSO` asset at all.

### P1 — Major / Functional Regressions
3. **Grip Multiplier Overwrite Conflict (`SurfaceDetector` vs `TyreAndSurfaceSystem`):**
   - Both `SurfaceDetector.FixedUpdate()` and `TyreAndSurfaceSystem.FixedUpdate()` call `car.SetSurfaceGripMultiplier()`, creating a last-writer-wins race where surface grip or tyre PSI/chain bonuses can overwrite each other.
4. **Secondary Map HUD Divergence (`HaldwaniNainital.unity` & `HillDrive.unity`):**
   - `UttarakhandRoute.unity` has the revamped HUD (`SteeringSideRoot` 415px right, left pedals, dedicated `R` button, clean layout), whereas `HaldwaniNainital.unity` and `HillDrive.unity` still use the older HUD layout (`H-BRAKE`, steering on left).
5. **Quality Preset `PlayerPrefs` Key Mismatch:**
   - `MainMenuController.cs` writes `HillDrive_QualityPreset`, while `QualityPresetController.cs` reads/writes `HillDrive_MobileQualityPreset`. Changes in the Main Menu Settings drawer do not carry into gameplay scenes.
6. **Legacy Yield Policy Variants Unimplemented (`IYieldDecisionPolicy.cs`):**
   - `YieldRuleType.UphillYieldsToDownhill` and `YieldRuleType.SmallerYieldsToLarger` exist in the enum, but `YieldPolicyFactory.CreatePolicy()` falls through to `AiAlwaysYieldsPolicy`.

### P2 — Minor / Polish & Footprint
7. **Oversized Vehicle Meshes (`482.2 mb` content / `~278 MB` APK):**
   - `Mesh` accounts for `343.0 mb` (71.1%) of `ContentSizeSummary.txt`, led by `creta_hp.fbx` (`86.5 mb`).
8. **All-Collide Physics Matrix (`DynamicsManager.asset`):**
   - `LayerCollisionMatrix: fff...` enables collisions between all 32 layers instead of isolating Traffic/Player/Terrain/Triggers.
9. **Placeholder Audio & Procedural Fallback Meshes:**
   - All 15 clips in `Assets/_Project/Audio/` are `.wav` placeholders; chock/chains/particles use runtime/procedural geometry.
10. **Unused Packages in `Packages/manifest.json`:**
    - `com.unity.cinemachine` (6.6.0) and `com.unity.recorder` (5.1.8) are installed but unused by runtime camera/gameplay scripts.

---

## 2. Tech Debt Audit

### 2.1 Runtime `FindAnyObjectByType` Audit
Observed runtime calls in `Assets/_Project/Scripts/` (excluding `Editor/`):
- **Gameplay / Traffic:** `SingleLaneTrafficManager.cs` (lines 82–84), `SingleLaneTrafficCar.cs` (lines 212, 227), `PassingBayRegistry.cs` (lines 47–48), `OncomingTrafficCar.cs` (lines 35–36), `PlayerVehicleSpawner.cs` (lines 79, 82, 85, 88, 91, 126, 129, 132), `RouteProgressManager.cs` (lines 61–62).
- **Vehicle:** `SurfaceDetector.cs` (lines 133–135), `TyreAndSurfaceSystem.cs` (line 69).
- **Environment:** `HimalayanAmbienceController.cs` (lines 113, 115), `RoadsideLivestock.cs` (line 145), `WeatherAndAtmosphereController.cs` (lines 72, 79–80).
- **UI:** `CliffEdgeHudUI.cs` (line 32), `DebugPanel.cs` (lines 41, 46), `DriveHudController.cs` (lines 176, 239), `VehicleSetupPanel.cs` (line 56).

### 2.2 Hardcoded Values & Legacy Coupling
- `SingleLaneTrafficCar` hardcodes `passingBayTuckOffset = 1.45f` and `5.5s` wait timeout instead of reading `PassingBay` geometry from `RoadData`.
- `CarController` hardcodes 6-speed gear ratios `{4.15, 2.75, 1.85, 1.35, 1.00, 0.78}` and `finalDriveRatio = 3.85` rather than reading per-vehicle drivetrains from `CarSpecSO`.
- `VehicleCatalog.Vehicles[]` duplicates torque/speed/mass data alongside `CarSpecSO`.

---

## 3. WHAT I RECOMMEND NEXT (Top 10 Prioritized Tasks)

| Priority | Task | Effort | Key Risk / Dependency |
| :---: | :--- | :---: | :--- |
| **1** | **Complete AI Traffic Phases R3–R5** (`KinematicTrafficAgent` detection, braking, honk, yield negotiation, bay reverse/tuck + `EncounterDirector`, then disable `SingleLaneTrafficManager`). | **L** | Must preserve `0.000m` spline accuracy on hairpins and prevent deadlocks with player. |
| **2** | **Move `CarSpec_*.asset` to `Assets/Resources/CarSpecs/` & author missing 9 `CarSpecSO` assets** so `VehicleCatalog.LoadCarSpec()` works in Android APKs for all 15 vehicles. | **S** | Low risk; verify `CarController` + Stage A systems pick up non-null `CarSpecSO` on device. |
| **3** | **Unify `SurfaceDetector` & `TyreAndSurfaceSystem` grip multipliers** into a single multiplicative pipeline (e.g., `baseSurfaceGrip * tyreModifier`) instead of two `SetSurfaceGripMultiplier()` calls. | **S** | Needs quick drive test on mud/gravel/snow to confirm climb traction balance. |
| **4** | **Unify `QualityPresetController` & `MainMenuController` pref key** (`HillDrive_QualityPreset` vs `HillDrive_MobileQualityPreset`). | **S** | Zero risk; immediate fix for quality setting persistence. |
| **5** | **Sync revamped HUD prefab/layout to `HaldwaniNainital.unity` & `HillDrive.unity`** so all 3 driving maps match `UttarakhandRoute.unity`. | **M** | Check `CarInputProvider` & `DriveHudController` scene serialized references. |
| **6** | **Decimate/LOD oversized vehicle FBX meshes** (especially `creta_hp.fbx` at `86.5 mb`) to shrink APK from `~278 MB` under `150 MB` and cut mobile RAM. | **M** | Verify wheel pivots and `BoxCollider` clearance (`minY = +0.42m`) remain intact. |
| **7** | **Configure `DynamicsManager.asset` Layer Collision Matrix** to stop unnecessary layer-vs-layer broadphase checks. | **S** | Verify `WheelCollider`s, `RoadHazardZone`, and `WaterCrossingVolume` triggers still fire. |
| **8** | **Replace placeholder `.wav` audio clips** with authentic diesel/petrol engine loops, pahadi horn, and compressed Vorbis/ADPCM import settings. | **M** | Audio balancing across `CarEffectsController` & `HimalayanAmbienceController`. |
| **9** | **Eliminate runtime `FindAnyObjectByType` calls** via explicit inspector wiring or `PlayerVehicleSpawner` dependency injection. | **M** | Reduces scene load hiccups and null-ref surprises. |
| **10** | **Remove unused `Cinemachine` & `Recorder` packages** from `Packages/manifest.json` after confirming zero references. | **S** | Check Editor scripts for any incidental imports before removing. |


---

# 10 — Assets, Placeholders & Test/Debug Guide

---

## 1. Packages & Third-Party Dependencies

Observed from `Packages/manifest.json`:

| Package | Version | Usage Status |
| :--- | :---: | :--- |
| `com.unity.render-pipelines.universal` (URP) | `17.6.0` | `WORKING` — Active render pipeline |
| `com.unity.inputsystem` | `1.20.1` | `WORKING` — Editor keyboard & mobile touch/accel input |
| `com.unity.splines` | `2.9.2` | `WORKING` — Mountain road splines (`UttarakhandRoute`, `RoadData`, `SingleLaneTrafficCar`) |
| `com.unity.ugui` | `2.6.0` | `WORKING` — Main Menu & Driving HUD |
| `com.unity.cinemachine` | `6.6.0` | `PLACEHOLDER / UNUSED` — Installed, replaced by custom `CameraManager` / `ChaseCameraController` |
| `com.unity.recorder` | `5.1.8` | `PLACEHOLDER / UNUSED` — Installed, not used by runtime |

---

## 2. Vehicle Prefabs & Models

### 2.1 Playable Gameplay Prefabs (`Assets/Resources/Vehicles/`)
All **15** playable prefabs exist and match `VehicleCatalog.Vehicles[]`:
- `AltoCar.prefab`, `BoleroCar.prefab`, `DefenderCar.prefab`, `DusterCar.prefab`, `FortunerCar.prefab`, `G63Car.prefab`, `GypsyCar.prefab`, `HiluxCar.prefab`, `JimnyCar.prefab`, `RaptorCar.prefab`, `SafariCar.prefab`, `ScorpioCar.prefab`, `ScorpioNCar.prefab`, `TharCar.prefab`, `WranglerCar.prefab`.

### 2.2 Menu Showcase Preview Prefabs (`Assets/Resources/Prefabs/Showcase/`)
All **15** lightweight preview-only prefabs (`Showcase_<Id>.prefab`) exist and are pooled by `MainMenuController`.

### 2.3 Oversized / Unoptimized Source Meshes
- `creta_hp.fbx` (`86.5 mb` in `ContentSizeSummary.txt`) is the largest single asset in the build; `Mesh` total is `343.0 mb` of `482.2 mb`.

---

## 3. Procedural & Placeholder Assets (Exact Plug-In Slots)

| Category | Current Asset / Implementation | Status | Plug-In Slot for Production Replacement |
| :--- | :--- | :---: | :--- |
| **Engine / Tyre / Ambient Audio** | 15 `.wav` clips in `Assets/_Project/Audio/` (`Engine_Loop_Placeholder.wav`, `Tire_Skid_Placeholder.wav`, `Dirt_Gravel_Placeholder.wav`, `Horn_Pahadi.wav`, etc.) | `PLACEHOLDER` | Replace `.wav` files in `Assets/_Project/Audio/` or assign on `CarEffectsController` / `HimalayanAmbienceController` / `WaterWadingHandler` / `RoadsideLivestock` |
| **Unused Starter Audio** | `Assets/SourceFiles/SoundFX/` (`Music_Ethereal.ogg`, `Music_Exciting.ogg`, `Music_Suspenseful.ogg`, `TimmyRobot/Sfx/`) | `UNUSED` | Safe to remove or wire to `MainMenuController` BGM |
| **Wheel Chock & Snow Chains** | Procedural/runtime visual geometry created by `HillStartAndChockSystem` / `TyreAndSurfaceSystem` | `PLACEHOLDER` | Assign dedicated prefabs on `HillStartAndChockSystem` / `TyreAndSurfaceSystem` |
| **Menu Shadow** | `MenuBlobShadow` quad under `previewTurntable` in `MainMenu.unity` | `PLACEHOLDER / INTENTIONAL` | Kept intentionally for 60 FPS mobile menu performance |
| **Roadside Livestock** | Procedural node animation (`headTransform`, `bodyTransform`, `legTransforms`) on `RoadsideLivestock` | `PLACEHOLDER` | Replace with rigged/animated cow & goat prefabs keeping `RoadsideLivestock` component |
| **`CarSpecSO` Data** | Only 6 `.asset` files in `Assets/_Project/Data/CarSpecs/` (`Alto`, `Bolero`, `Duster`, `G63`, `Thar`, `Wrangler`) | `PARTIAL` | Move to `Assets/Resources/CarSpecs/` and create remaining 9 `CarSpecSO` assets |

---

## 4. Test & Debug Guide (`DebugPanel.cs` & Editor Tools)

### 4.1 Runtime Debug Panel (`Assets/_Project/Scripts/UI/DebugPanel.cs`)
On-screen `OnGUI` debug cheats (lines 119–191) for QA & device testing:
- **Thermal:** `Heat Brakes (+120C)`, `Heat Engine (+30C)`, `Cool Down All`
- **Recovery / Grip:** `Place/Remove Chock`, `Toggle Hill-Start`, `Equip/Remove Snow Chains`
- **Tyre Pressure:** `Low PSI (20)`, `Std PSI (32)`, `High PSI (38)`
- **Environment / Localization:** `Toggle Language (EN/HI)`, `Refuel 100%`, `Cycle Weather`
- **Events:** `Test Puncture Event`, `Test Breakdown Event`

### 4.2 Main Menu Dev Perf Overlay (`MainMenuController.cs`)
- Wrapped in `#if DEVELOPMENT_BUILD || UNITY_EDITOR`: on-screen `PERF: ON/OFF` toggle displays live `FPS`, last vehicle switch `ms`, and switch GC `KB`.

### 4.3 Keyboard Shortcuts in Editor (`CarInputProvider.cs`)
- `WASD` / Arrow Keys: Throttle, Brake/Reverse, Steer
- `Space`: Handbrake | `R`: Reset car | `C`: Cycle camera | `L`: Toggle lights | `V`: Horn

### 4.4 Editor Menu Generators (`Assets/_Project/Scripts/Editor/`)
- `AndroidMobileOptimizer.cs` (`HillDrive/5. Apply Android Mobile Optimizations`)
- `MenuOptimizationUtility.cs`, `MainMenuBuilder.cs`, `UttarakhandRouteGenerator.cs`, `HaldwaniNainitalGenerator.cs`, `StageASceneSetup.cs`, `CarSpecFactory.cs`, `VehicleCatalogBuilder.cs`, `TrafficPrefabsBuilder.cs`, `SetupSceneTraffic.cs`.


---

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


---

# Feature Status Table (CSV)

```csv
Feature,System,Status,Main files,Tunables location,Known issues
Main Menu 3D Turntable & LRU Pool,UI / Menu,WORKING,Assets/_Project/Scripts/UI/MainMenuController.cs,MainMenuController (maxPooledPreviews=4; mobileMenuRenderScale=0.80),Quality pref key HillDrive_QualityPreset differs from QualityPresetController
Playable Vehicle Prefabs (15),Vehicle / Data,WORKING,"Assets/Resources/Vehicles/*.prefab; Assets/_Project/Scripts/Vehicle/VehicleCatalog.cs",VehicleCatalog.Vehicles[],Duplicates torque/mass data alongside CarSpecSO
CarSpecSO Runtime Loading,Vehicle / Data,BROKEN,"Assets/_Project/Scripts/Vehicle/VehicleCatalog.cs; Assets/_Project/Data/CarSpecs/*.asset",VehicleCatalog.LoadCarSpec(),Returns null in Android APK (assets not in Resources/CarSpecs; only 6 of 15 exist)
Drivetrain & 6-Speed Physics,Vehicle Physics,WORKING,Assets/_Project/Scripts/Vehicle/CarController.cs,"CarController (gearRatios, finalDriveRatio=3.85, maxBrakeTorque=3800)",Gear ratios hardcoded instead of driven per-car by CarSpecSO
Ground Clearance & Suspension,Vehicle Physics,WORKING,Assets/_Project/Scripts/Vehicle/CarController.cs,"CarController (antiRollStiffness 6500/5500, downforceFactor=35)",None major; BoxCollider minY=+0.42m
Thermal & Brake Fade (Stage A),Vehicle Systems,WORKING,Assets/_Project/Scripts/Vehicle/VehicleThermalSystem.cs,VehicleThermalSystem.cs,None major
Hill-Start & Wheel Chock (Stage A),Vehicle Systems,WORKING,Assets/_Project/Scripts/Vehicle/HillStartAndChockSystem.cs,HillStartAndChockSystem.cs,Chock mesh is procedural placeholder
Tyre PSI & Snow Chains (Stage A),Vehicle Systems,PARTIAL,Assets/_Project/Scripts/Vehicle/TyreAndSurfaceSystem.cs,TyreAndSurfaceSystem.cs,FixedUpdate grip multiplier conflicts with SurfaceDetector
Surface Detection,Vehicle Systems,PARTIAL,Assets/_Project/Scripts/Vehicle/SurfaceDetector.cs,SurfaceDetector.cs,Calls SetSurfaceGripMultiplier() in FixedUpdate competing with TyreAndSurfaceSystem
Fuel & Water Wading,Vehicle Systems,WORKING,"Assets/_Project/Scripts/Vehicle/FuelSystem.cs; Assets/_Project/Scripts/Vehicle/WaterWadingHandler.cs",FuelSystem / WaterWadingHandler,Placeholder audio clips
Bilingual Localization (EN/HI),Core / UI,WORKING,Assets/_Project/Scripts/Core/LocalizationManager.cs,PlayerPrefs HillDrive_Language,None major
UttarakhandRoute (7.4 km Main Map),World / Maps,WORKING,Assets/_Project/Scenes/UttarakhandRoute.unity,RoadData (7404m spline; 57 bays),Active legacy AI traffic degrades route playability
HaldwaniNainital & HillDrive Maps,World / Maps,PARTIAL,"Assets/_Project/Scenes/HaldwaniNainital.unity; Assets/_Project/Scenes/HillDrive.unity",Scene HUD & spawner,Still use older HUD layout (H-BRAKE / steering left)
Legacy Single-Lane Traffic,AI Traffic,BROKEN,"Assets/_Project/Scripts/Gameplay/Traffic/SingleLaneTrafficManager.cs; SingleLaneTrafficCar.cs",SingleLaneTrafficManager (maxActiveVehicles=8),Update() transform teleportation; world SphereCast fails on hairpins; 5.5s deadlock
New Kinematic Traffic (R1-R2),AI Traffic,PARTIAL,"Assets/_Project/Scripts/Gameplay/Traffic/RoadData.cs; KinematicTrafficAgent.cs",RoadData (57 bays 91.7-165.7m spacing),R1+R2 verified (0.000m dev); R3-R5 (detect/yield/reverse/EncounterDirector) NOT IMPLEMENTED
Roadside Livestock,Environment / AI,WORKING,Assets/_Project/Scripts/Environment/RoadsideLivestock.cs,"RoadsideLivestock (approach=22m, horn=45m, wait=3.2s)",Procedural limb animation placeholder
Driving HUD (Uttarakhand),UI / HUD,WORKING,Assets/_Project/Scripts/UI/DriveHudController.cs,DriveHudController.cs,Zero-GC cached readouts
Touch Steering & Input,Input,WORKING,"Assets/_Project/Scripts/Input/CarInputProvider.cs; TouchSteeringWheel.cs","TouchSteeringWheel (maxWheelAngle=220, responseExponent=1.55)",None major
Camera System (Chase/Hood/FPV),Camera,WORKING,"Assets/_Project/Scripts/Camera/CameraManager.cs; ChaseCameraController.cs; FixedAnchorCameraRig.cs","FixedAnchorCameraRig (FOV 65-78, smooth 35/24)",Cinemachine package installed but unused
Audio Effects & Ambience,Audio,PLACEHOLDER,"Assets/_Project/Scripts/Vehicle/CarEffectsController.cs; Assets/_Project/Audio/*.wav",CarEffectsController (pitch 0.72-2.05),All 15 .wav clips are placeholders
Quality Presets & Mobile Perf,Performance,PARTIAL,"Assets/_Project/Scripts/Environment/QualityPresetController.cs; AndroidMobileOptimizer.cs",QualityPresetController (30/60 FPS presets),Reads HillDrive_MobileQualityPreset instead of MainMenu HillDrive_QualityPreset
Android IL2CPP ARM64 Build,Build,WORKING,ProjectSettings/ProjectSettings.asset,MinSDK 26 / ARM64 / Linear,APK ~278 MB due to 343 MB uncompressed meshes (creta_hp.fbx 86.5 MB)
```
