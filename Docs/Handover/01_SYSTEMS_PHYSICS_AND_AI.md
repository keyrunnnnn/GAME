# 01. Vehicle Physics, Systems & AI Traffic

**Last Updated:** 2026-12-08 (fix/autopilot-all-v2 + LODGroup Retrofit, APK 191.27 MB @ 19:30:14)

---

# 02. Vehicle Physics & Wheel Synchronization

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) â€” `CarController.cs` reduced to `855` lines after removing dead legacy drivetrain block (`A1`).

## 1. `Rigidbody` & Project Physics Settings
- **Project Time (`ProjectSettings/TimeManager.asset`):** `Fixed Timestep = 0.02 s` (`50 Hz`), `Maximum Allowed Timestep = 0.3333 s`.
- **Project Physics (`ProjectSettings/DynamicsManager.asset`):** `Gravity = (0, -9.81, 0) m/s^2`, `DefaultContactOffset = 0.01 m`.
- **Player Car `Rigidbody` (`CarController.Awake()`):**
  - `mass`: `780â€“2450 kg` loaded from per-vehicle `CarSpecSO` (all 13 prefabs now carry their matching `CarSpecSO` directly + `PlayerVehicleSpawner` reinforces via `VehicleCatalog.LoadCarSpec()`).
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
  - High speeds (`25â€“100 km/h`): gently dampens steering authority (`1.0x -> 0.68x`) to prevent oversteer on mountain highways.
  - Smooth rate-limited `MoveTowards` (`10..16 rad/s` scaled by `HillDrive_SteerSens` `0.5fâ€“1.8f`) prevents touch snapping while preserving keyboard/controller responsiveness.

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

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`)

| Feature | Status | Main Files | How It Works | Verification Status |
| :--- | :---: | :--- | :--- | :--- |
| **Main Menu & Navigation** | **WORKING** | `MainMenuController.cs`, `MainMenu.unity` | Right-side 5-button `VerticalLayoutGroup` (`Start`, `Select Map`, `Customize`, `Settings`, `Quit`), interactive 3D turntable, full-screen opaque Route Selector (all 5 maps + `< BACK`), full-screen Settings (`Quality`, `Steer Side`, `Oncoming Traffic`). | Static verified; live click-through `NOT TESTED` |
| **Vehicle Customization (9 Categories)** | **WORKING** | `VehicleCustomizeUI.cs`, `CarCustomizationApplier.cs` | Body Color, Alloy Wheels, Tires, Headlights, Front Grille, Fender, URP Transparent Window Tint, rotation-independent Number Plates, enlarged/raised Rear Window Text. Persisted via `VehicleCustomizationStore`. | Code verified; visual check on all 13 cars `NOT TESTED` |
| **Progression, Unlock & 4-Stat Upgrades** | **WORKING** | `PlayerProgressionManager.cs`, `MissionManager.cs`, `MainMenuController.cs`, `CarController.cs`, `Resources/Missions/` (6 assets) | Versioned JSON save, Coins/XP/Level, 6 missions, starter cars (`BoleroCar`, `TharCar`, `AltoCar`), interactive `UNLOCK (N COINS)` & `GARAGE UPGRADES` (`Engine/Brakes/Suspension/Tyres` Lv 0â€“3 applied live at spawn) with `UI_Click`/`UI_Unlock` SFX, top-left `ProgressionHudBar` + `MissionsPopup`. | `9/9` tests + PlayMode verified |
| **Route Radar, Reverse Assist & PB Delta** | **WORKING** | `MountainMiniMapUI.cs`, `ReverseAssistUI.cs`, `RouteProgressManager.cs`, `DriveHudController.cs` | Zero-GC heading-up `180 m` road/passing-bay/traffic radar, rear obstacle distance assist bar while reversing, and per-checkpoint PB split deltas (`-1.2s PB`). Auto-attached on all 5 maps. | Live PlayMode verified on `HaldwaniNainital` (`radar=True, revAssist=True, 0 errors`) |
| **Unified Traffic AI & Oncoming Toggle** | **WORKING** | `EncounterDirector.cs`, `KinematicTrafficAgent.cs`, `RoadData.cs`, `PassingBayRegistry.cs`, `Resources/TrafficConfigs/` (5 assets) | Active on all 5 gameplay maps (`12â€“19` prefabs, `MapTrafficConfigSO` wired, legacy `SingleLaneTrafficManager` deactivated, `Traffic_Alto` cleaned). `IsOncomingTrafficEnabled` toggle in Main Menu & in-game HUD immediately despawns active oncoming agents on OFF. | PlayMode verified (`UttarakhandRoute`: `4 -> 0` on OFF; `Joshimath`: `4` active agents); live driving encounters `NOT TESTED` |
| **Vehicle Audio & 4-Class Engines** | **WORKING** | `VehicleAudioController.cs`, `AudioManager.cs`, `CarEffectsController.cs`, `Resources/AudioConfigs/` (13 assets), `Engine_{Petrol_Small,Diesel_SUV,Pickup_Turbo,V8_Offroad}.wav` | Single engine loop (`CarEffectsController` yields to `VehicleAudioController`), 4 distinct synthesized engine classes assigned across all 13 vehicles, smooth RPM pitch-dip shifts (`Impact_Thud` cleared), `PoA=0`, `2.0s` startup impact guard. | `9/9` tests + PlayMode verified (`audio=1 (Engine_Petrol_Small)`) |
| **Headlights & Brake Lights** | **WORKING** | `CarLightsController.cs` | `HasAnyValidRenderer()` detects null arrays, auto-discovers by mesh/material name, creates fallback emissive lenses if fused, auto-aligns `Headlight_L`/`R` beams to front bounds. | PlayMode verified on `GypsyCar` (`headNonNull=2/2, brakeNonNull=4/4`) |
| **Wheel Binding & Wobble Fix** | **WORKING** | `WheelVisualBinder.cs`, `CarController.cs` | Local `MeshFilter` bounds + `WheelCollider` mid-Z bucketing + geometric rescue pass (`FortunerCar` `10,10,10,10` meshes); separated steer (Y) & spin (X) with hub X/Z lock. | PlayMode verified on `GypsyCar` & `FortunerCar` |
| **Mobile Input, Reverse & Horn** | **WORKING** | `CarInputProvider.cs`, `TouchSteeringWheel.cs`, `HoldButton.cs` | Speed-dependent steering damping (`1.0x -> 0.68x`), `ReverseButtonHeld` fix, `PositionHornOppositeSteering()` synced in `ApplySteeringSideLayout()`, wired across all 5 maps (including `JoshimathBugyalRoute`). | PlayMode spawn/input verified; Android multitouch `NOT TESTED` |
| **Camera System (Chase / FPV)** | **WORKING** | `CameraManager.cs`, `ChaseCameraController.cs`, `FixedAnchorCameraRig.cs`, `CarSpecSO.cs` | Per-vehicle calibrated Indian RHD `fpvCameraLocalOffset` stored in all 13 `CarSpecSO` assets + `nearClipPlane = 0.08f`. | PlayMode verified (`GypsyCar` `(0.26, 1.62, 0.59)`); visual cabin check on 13 cars `NOT TESTED` |
| **Weather & Ambience** | **WORKING** | `WeatherAndAtmosphereController.cs`, `HimalayanAmbienceController.cs`, `RiverWaterFlowAnimator.cs` | `Mat_Weather_Rain.mat` & `Mat_Weather_Snow.mat` assigned on all 4 affected maps (`BrokenMats=0`); `_FlowSpeed` Vector/Float shader error fixed. | PlayMode verified (`0` console errors) |
| **Fuel, Thermal, Chock, Tyres, Wading** | **WORKING** | `FuelSystem.cs`, `VehicleThermalSystem.cs`, `HillStartAndChockSystem.cs`, `TyreAndSurfaceSystem.cs`, `WaterWadingHandler.cs`, `VehicleSetupPanel.cs` | Attached & configured in `PlayerVehicleSpawner` BEFORE HUD/Camera binding; integrated with `DriveHudController` & `VehicleSetupPanel`. | PlayMode HUD binding verified (`thermal=True, chock=True, tyre=True`) |
| **Route Progress & Checkpoints** | **WORKING** | `RouteProgressManager.cs` | Spline progress, checkpoints, auto-respawn, 1â€“3 star rating, best climb times, live 100m odometer + summit Coin/XP/Mission triggers. | PlayMode verified; full start-to-finish drive `NOT TESTED` on any map |
| **Quality Presets & Stability** | **WORKING** | `QualityPresetController.cs`, `CrashAndPerfWatchdog.cs`, `GameplayTestMode.cs` | 3 runtime presets (`BatterySaver30`, `Balanced60`, `HighFidelity60`), Editor URP dirty-mutation guard, `GameplayTestMode` opt-in default (`CleanRoad=False`). | PlayMode verified (`0` errors, `0` warnings) |
| **Damage / Puncture / Breakdown** | **PLACEHOLDER** | `CarEvents.cs`, `DebugPanel.cs` | Event hooks & DebugPanel test buttons exist; no full gameplay damage/repair loop yet. | Placeholder |

---

# 05 â€” Unified AI Traffic & Roadside Obstacles

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) â€” Traffic config untouched.

**Status Summary:**
- **Unified Kinematic Traffic Architecture (`EncounterDirector` + `KinematicTrafficAgent` + `RoadData` + `PassingBayRegistry` + `MapTrafficConfigSO`):** **`WORKING` across all 5 gameplay maps!**
- **Legacy Traffic (`SingleLaneTrafficManager`):** **`DEACTIVATED / RETIRED`** in `UttarakhandRoute` and `DevprayagRoute` (`ActiveLegacyTraffic = 0` across all 5 maps).
- **Oncoming Traffic ON/OFF Toggle:** **`WORKING` & Live PlayMode Verified** (Main Menu Settings + In-Game Settings Drawer; live despawn confirmed `4 -> 0` oncoming agents on toggle OFF).
- **Roadside Livestock (`RoadsideLivestock`):** **`WORKING`** â€” Reacts to approach and `CarEffectsController.OnPlayerHornHonked`.

---

## 1. Unified Traffic Architecture (All 5 Maps)

| Component | Script / Asset | Role | Current Status |
| :--- | :--- | :--- | :--- |
| **`EncounterDirector`** | `Assets/_Project/Scripts/Gameplay/Traffic/EncounterDirector.cs` | Master pool/streaming manager (`maxActiveVehicles`, `min/maxSpawnAhead`, `despawnDistance`). Auto-loads `MapTrafficConfigSO` fallback by scene name if null, uses `"Player"`-tag lookup, strips stray player controllers (`CarController`, `SurfaceDetector`, `WheelCollider`, etc.) & `playOnAwake` from traffic prefabs. | **ACTIVE on 5/5 maps** (`12â€“19` traffic prefabs wired). Live PlayMode verified on `UttarakhandRoute` (`4` agents) & `JoshimathBugyalRoute` (`4â€“5` agents). |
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
  1. `MainMenu` â†’ Settings â†’ `ONCOMING TRAFFIC: ON / OFF` (`MainMenuController.EnsureOncomingTrafficToggleButton()`).
  2. In-Game Pause/Settings Drawer â†’ `TRAFFIC: ONCOMING ON / OFF` (`DriveHudController.EnsureInGameOncomingTrafficToggle()`).

---

## 3. Critical Traffic Fixes Applied (Dec 8, 2026)
1. **`GameplayTestMode` CleanRoad Bug:** Previously defaulted to `CleanRoad = true`, silently disabling `EncounterDirector` (`ed.enabled = false`), all roadblocks, and all hazards in Editor & Dev builds. Switched to opt-in default (`false`, `HD_CleanRoad_Master_v2`).
2. **4/5 Maps Missing Traffic Config & Prefabs:** Wired `TrafficConfig_*.asset` + `19` `Traffic_*.prefab` references onto `EncounterDirector` in `JoshimathBugyalRoute`, `DevprayagRoute`, `HaldwaniNainital`, and `HillDrive`.
3. **`Traffic_Alto.prefab` Stray Player Controller:** Stripped player `CarController`, `SurfaceDetector`, `CarEffectsController`, `FuelSystem`, and `WheelCollider` from `Traffic_Alto.prefab` (which previously caused `FindAnyObjectByType<CarController>()` to grab a traffic car on `JoshimathBugyalRoute`) and added defensive stripping in `EncounterDirector.ConvertToKinematicAgent()`.
4. **Traffic `playOnAwake` Horn Blasts:** Disabled `playOnAwake` across all 19 `Traffic_*.prefab` assets and scene-baked `TrafficPool_Root/*/HornAudio` objects.

## 4. Remaining Untested Items
- Live head-on narrow-road passing-bay encounters, hill-side yield deadlocks, and long-session streaming across all 5 maps remain **`NOT TESTED`** via full manual driving.

