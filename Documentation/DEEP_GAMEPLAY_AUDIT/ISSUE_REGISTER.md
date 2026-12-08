# HILL DRIVE UTTARAKHAND — MASTER ISSUE REGISTER

**Audit Date:** 2026-12-08 | **Unity:** `6000.6.11f1` | **URP:** `17.6.0` | **Target:** Android ARM64 / IL2CPP
**Mode:** Analysis Only (Zero project modifications performed)

---

## Summary Counts
- **Total Issues Logged:** `24`
- **P0 (Critical):** `5` (`MAP-001`, `VIS-001`, `VEH-001`, `AUD-001`, `PROG-001`)
- **P1 (High):** `9` (`AUD-002`, `AUD-003`, `TRA-001`, `TRA-002`, `TRA-003`, `PERF-001`, `PERF-002`, `CAM-001`, `PROG-002`)
- **P2 (Medium):** `7` (`VIS-002`, `VIS-003`, `VEH-002`, `VEH-003`, `TRA-004`, `UI-001`, `TECH-001`)
- **P3 (Low):** `3` (`AUD-004`, `TECH-002`, `TECH-003`)

---

## P0 — CRITICAL ISSUES

### MAP-001
1. **Unique Issue ID:** `MAP-001`
2. **Category:** `MAP` (Roads and Environment)
3. **Severity:** `P0 — Critical`
4. **Short Title:** `JoshimathBugyalRoute` is missing `CarInputProvider` (player vehicle cannot be driven)
5. **Detailed Description:** `Assets/_Project/Scenes/JoshimathBugyalRoute.unity` contains zero `CarInputProvider` components (even including inactive GameObjects). `PlayerVehicleSpawner.BindAllSystems()` calls `FindAnyObjectByType<CarInputProvider>()`, which returns `null`, leaving the spawned vehicle completely unresponsive to touch and keyboard driving controls.
6. **Exact Scene / Script:** `Assets/_Project/Scenes/JoshimathBugyalRoute.unity`; `Assets/_Project/Scripts/Gameplay/PlayerVehicleSpawner.cs`
7. **Exact Location:** Scene root hierarchy (`CarInputController` absent); `PlayerVehicleSpawner.cs` lines 99–100.
8. **Reproduction Steps:** Open `JoshimathBugyalRoute.unity` → inspect hierarchy for `CarInputProvider` → enter PlayMode and attempt to steer/accelerate.
9. **Expected Behaviour:** `CarInputProvider` exists in scene, binds to spawned `CarController`, and routes touch/keyboard inputs to the vehicle.
10. **Actual Observed Behaviour:** `Object.FindObjectsByType<CarInputProvider>(FindObjectsInactive.Include)` returned `0` in `JoshimathBugyalRoute.unity`.
11. **Evidence:** Multi-scene static inspection (`Systems: RPM=True, Spawner=True, CamMgr=True, Input=False, HUD=True`) and targeted query (`JOSHIMATH CarInputProvider (incl inactive): 0`).
12. **Status:** `Confirmed` (Static scene inspection)
13. **Recommended Solution:** Add the standard `CarInputController` (`CarInputProvider`) object to `JoshimathBugyalRoute.unity` and bind its HUD control references (`TouchSteeringWheel`, `Gas`, `Brake`, `Reverse`, `Handbrake`, `Horn`, `CameraManager`, `RouteProgressManager`, `DriveHudController`).
14. **Dependencies:** `HillDriveCanvas` HUD references in `JoshimathBugyalRoute.unity`.
15. **Estimated Complexity:** `Low`

### VIS-001
1. **Unique Issue ID:** `VIS-001`
2. **Category:** `VIS` (Visual Quality)
3. **Severity:** `P0 — Critical`
4. **Short Title:** `CarLightsController` has all-null serialized renderer arrays on 12 of 13 vehicles, silently breaking brake lights and headlight lens glow
5. **Detailed Description:** All 12 non-Thar vehicle prefabs cloned `TharCar`'s serialized `headlightRenderers` (length 6), `brakeLightRenderers` (length 4), and `reverseLightRenderers` (length 2) arrays, but every slot is `null`. Because `CarLightsController.AutoDiscoverRenderersIfEmpty()` only checks `array == null || array.Length == 0`, it skips discovery and fallback lens creation completely.
6. **Exact Prefab / Script:** 12 prefabs under `Assets/Resources/Vehicles/` (`BoleroCar`, `FortunerCar`, `ScorpioNCar`, `GypsyCar`, etc.); `Assets/_Project/Scripts/Vehicle/CarLightsController.cs`
7. **Exact Location:** `CarLightsController.cs` lines 69–72 (`AutoDiscoverRenderersIfEmpty`).
8. **Reproduction Steps:** Spawn `GypsyCar` (or any non-Thar prefab) in `UttarakhandRoute` PlayMode, press Brake or toggle Headlights.
9. **Expected Behaviour:** Rear brake light lenses illuminate red on braking; front headlight lenses glow when headlights are ON.
10. **Actual Observed Behaviour:** Runtime inspection on `GypsyCar` confirmed `headArr=6(nonNull=0), brakeArr=4(nonNull=0)`; zero brake/headlight mesh renderers receive emissive materials.
11. **Evidence:** Prefab inspection (`BoleroCar`, `FortunerCar`, `ScorpioNCar`: `null=6/4/2`) + Live PlayMode inspection on `GypsyCar` (`CarLightsController: headArr=6(nonNull=0), brakeArr=4(nonNull=0)`).
12. **Status:** `Confirmed` (Reproduced in PlayMode)
13. **Recommended Solution:** Update `AutoDiscoverRenderersIfEmpty()` to check whether arrays contain **zero non-null active renderers** (not just `Length == 0`), and audit/strip broken serialized null slots from all 12 prefabs.
14. **Dependencies:** `CarCustomizationApplier` (ensure headlight tint & headlight emission do not fight over the same material).
15. **Estimated Complexity:** `Low`

### VEH-001
1. **Unique Issue ID:** `VEH-001`
2. **Category:** `VEH` (Vehicle and Physics)
3. **Severity:** `P0 — Critical`
4. **Short Title:** `FortunerCar` has fused/unbound front wheels (`0,0,2,2`) and 1.24 million triangles
5. **Detailed Description:** `Assets/Resources/Vehicles/FortunerCar.prefab` reports `WheelVisualBinder.auditNotes = "Fused/incomplete wheels (0,0,2,2) — needs model fix"`. Its front wheels cannot be separated into `WheelPivot_FL`/`FR`, preventing front steering/spin visuals. Additionally, the prefab contains `1,239,901` triangles across `329` MeshRenderers.
6. **Exact Prefab / Script:** `Assets/Resources/Vehicles/FortunerCar.prefab`; `Assets/_Project/Models/Vehicles/Fortuner/fortuner_2021.fbx`; `Assets/_Project/Scripts/Vehicle/WheelVisualBinder.cs`
7. **Exact Location:** `FortunerCar` prefab hierarchy (`VisualModel`).
8. **Reproduction Steps:** Inspect `FortunerCar.prefab` `WheelVisualBinder` and `MeshFilter` triangle counts.
9. **Expected Behaviour:** All 4 wheels bind cleanly to centered pivots and vehicle polycount fits mobile budget (`< 80k` tris).
10. **Actual Observed Behaviour:** Front quadrants have 0 detected wheel meshes (`0,0,2,2`), total triangle count is `1,239,901`.
11. **Evidence:** Prefab audit (`[FortunerCar] Tris=1239901, MRs=329, Wheels: bound=False,fused=False,notes='Fused/incomplete wheels (0,0,2,2) — needs model fix'`).
12. **Status:** `Confirmed` (Static prefab inspection)
13. **Recommended Solution:** Decimate `FortunerCar` source/batched mesh to `< 60k` tris and split/assign dedicated FL/FR/RL/RR wheel pivots in the prefab.
14. **Dependencies:** `CarController.BindWheelVisuals`, `CarCustomizationApplier` rim/tire targets.
15. **Estimated Complexity:** `High`

### AUD-001
1. **Unique Issue ID:** `AUD-001`
2. **Category:** `AUD` (Audio)
3. **Severity:** `P0 — Critical`
4. **Short Title:** Dual competing engine audio loops play simultaneously at different pitches on every player vehicle
5. **Detailed Description:** Every vehicle prefab includes legacy `CarEffectsController` with `Audio_Engine` (`Engine_Loop_Placeholder`, `playOnAwake=true`, pitch `0.72–2.05`). At spawn, `PlayerVehicleSpawner.ConfigureCarComponents()` dynamically attaches `VehicleAudioController`, which starts a SECOND looping `AudioSource` playing `Engine_Loop_Placeholder` at a different pitch (`0.82` idle on Gypsy). Both loops play continuously on top of each other, creating phasing/droning audio artifacts and bypassing unified volume mixing.
6. **Exact Prefab / Script:** All 13 prefabs in `Assets/Resources/Vehicles/`; `PlayerVehicleSpawner.cs` L137–138; `CarEffectsController.cs` L92–115; `VehicleAudioController.cs` L38–46.
7. **Exact Location:** `PlayerVehicleSpawner.cs` L137–138; `CarEffectsController.cs` L102.
8. **Reproduction Steps:** Enter PlayMode in `UttarakhandRoute`, inspect active playing `AudioSource`s on the spawned player vehicle.
9. **Expected Behaviour:** Exactly ONE engine audio controller drives engine RPM sound, respecting `AudioManager.EngineVolume`.
10. **Actual Observed Behaviour:** Live PlayMode confirmed TWO simultaneous engine loops on `GypsyCar`: `GypsyCar (pitch=0.82, vol=0.32)` AND `Audio_Engine (pitch=0.72, vol=0.45)`.
11. **Evidence:** Live PlayMode output (`Total Playing AudioSources on Player Car: 2`).
12. **Status:** `Confirmed` (Reproduced in PlayMode)
13. **Recommended Solution:** Disable `CarEffectsController`'s legacy `engineAudio` (and set `playOnAwake = false` on all 13 vehicle prefabs) whenever `VehicleAudioController` is present, keeping `CarEffectsController` strictly for horn/particles/skid or migrating all audio cleanly into `VehicleAudioController`.
14. **Dependencies:** `AudioManager`, `CarEffectsController`, all 13 vehicle prefabs.
15. **Estimated Complexity:** `Low`

### PROG-001
1. **Unique Issue ID:** `PROG-001`
2. **Category:** `PROG` (Progression and Gameplay Loop)
3. **Severity:** `P0 — Critical`
4. **Short Title:** Mission system has zero mission assets (`Resources/Missions` = 0) and Progression UI is completely absent from Main Menu & HUD
5. **Detailed Description:** `MissionManager.LoadMissions()` loads from `Resources/Missions`, which contains **0** `MissionConfigSO` assets. Furthermore, neither `MainMenuController` nor `DriveHudController` displays Coins, XP, Level, active missions, mission completion notifications, or vehicle unlock/purchase buttons. Players cannot see or spend coins, unlock vehicles, or complete any missions.
6. **Exact Scripts / Folders:** `Assets/_Project/Scripts/Progression/PlayerProgressionManager.cs`, `MissionManager.cs`; `Assets/Resources/Missions/` (missing/empty); `MainMenuController.cs`, `DriveHudController.cs`.
7. **Exact Location:** `MissionManager.cs` L39; `MainMenu.unity` UI hierarchy; `HillDriveCanvas`.
8. **Reproduction Steps:** Query `Resources.LoadAll<MissionConfigSO>("Missions")`; open `MainMenu.unity` and check for Coin/XP/Level/Mission UI.
9. **Expected Behaviour:** 5–8 playable `MissionConfigSO` assets exist in `Resources/Missions/`; Coins, Level/XP, Missions, and Vehicle unlock/purchase state are visible and usable in UI.
10. **Actual Observed Behaviour:** `RESOURCES/MISSIONS COUNT: 0`; zero progression UI widgets exist on Home Screen or Gameplay HUD.
11. **Evidence:** Asset query (`RESOURCES/MISSIONS COUNT: 0`) and script inspection of `MainMenuController.cs` & `DriveHudController.cs`.
12. **Status:** `Confirmed` (Static inspection & asset query)
13. **Recommended Solution:** Create 6–8 `MissionConfigSO` assets in `Assets/Resources/Missions/`, add a non-intrusive top-left Coin/Level pill and Mission drawer in `MainMenu.unity`, wire vehicle lock/buy button state on `MainMenuController`, and show summit Coin/XP/Mission popups in `DriveHudController`.
14. **Dependencies:** `PlayerProgressionManager`, `MissionManager`, `RouteProgressManager`, `MainMenuController`.
15. **Estimated Complexity:** `Medium`

---

## P1 — HIGH PRIORITY ISSUES

### AUD-002
1. **Unique Issue ID:** `AUD-002`
2. **Category:** `AUD` (Audio)
3. **Severity:** `P1 — High`
4. **Short Title:** `HornAudio` (`Horn_Pahadi`) and `Audio_Engine` have `playOnAwake = true` on scene-baked objects, causing unwanted sound bursts on map load and traffic pool activation
5. **Detailed Description:** In `UttarakhandRoute` and `DevprayagRoute`, pooled legacy traffic cars (`AI_Traffic_Traffic_Thar_4`, `AI_Traffic_Traffic_Thar_18`) have `HornAudio` (`clip=Horn_Pahadi`) with `playOnAwake = true`, firing horns automatically when enabled. Additionally, scene-placed `TharCar/Audio_Engine` has `playOnAwake = true`, playing on frame 0 before `PlayerVehicleSpawner` destroys it at frame end.
6. **Exact Scenes / Objects:** `UttarakhandRoute.unity`, `DevprayagRoute.unity`, `HaldwaniNainital.unity`, `HillDrive.unity`, `JoshimathBugyalRoute.unity`; `GameSystems/SingleLaneTrafficSystem/TrafficPool_Root/*/HornAudio`, `TharCar/Audio_Engine`.
7. **Exact Location:** Scene hierarchy `AudioSource.playOnAwake = true` flags.
8. **Reproduction Steps:** Open `UttarakhandRoute` or `DevprayagRoute` and inspect `AudioSource.playOnAwake` across scene objects.
9. **Expected Behaviour:** Zero `HornAudio` or placeholder `Audio_Engine` sources have `playOnAwake = true`; audio initializes cleanly only after player vehicle spawn completes.
10. **Actual Observed Behaviour:** `UttarakhandRoute` has 6 `playOnAwake=true` AudioSources (2 `HornAudio`, 3 `Audio_Engine`, 1 null `Background_Ambient_Wind`); `DevprayagRoute` has 4.
11. **Evidence:** Multi-scene `PlayOnAwake` dump (`AI_Traffic_Traffic_Thar_4/HornAudio | clip=Horn_Pahadi | vol=0.72`).
12. **Status:** `Confirmed` (Static scene inspection)
13. **Recommended Solution:** Set `playOnAwake = false` on all vehicle prefabs, traffic prefabs, and scene-baked `AudioSource`s; disable `existingCar` immediately (`SetActive(false)`) before `Destroy()` in `PlayerVehicleSpawner.Awake()`.
14. **Dependencies:** `PlayerVehicleSpawner`, `TrafficPool_Root`, all 13 vehicle prefabs.
15. **Estimated Complexity:** `Low`

### AUD-003
1. **Unique Issue ID:** `AUD-003`
2. **Category:** `AUD` (Audio)
3. **Severity:** `P1 — High`
4. **Short Title:** All 13 vehicles share the exact same single placeholder engine clip (`Engine_Loop_Placeholder`) and assign `Impact_Thud` as `gearShiftClip`
5. **Detailed Description:** Every `AudioConfig_*.asset` in `Assets/Resources/AudioConfigs/` uses `Engine_Loop_Placeholder` for idle/engine, `Engine_Ignition_Start` for ignition, and `Impact_Thud` for `gearShiftClip` (explaining the original "breaking-stick / harsh thud" report). Vehicles differ only by pitch multipliers, not distinct engine timbres (hatchback vs heavy diesel SUV vs V8 G63/Raptor).
6. **Exact Assets:** All 13 `Assets/Resources/AudioConfigs/AudioConfig_*.asset`.
7. **Exact Location:** `VehicleAudioConfigSO.idleOrLowClip`, `gearShiftClip`.
8. **Reproduction Steps:** Inspect all 13 `VehicleAudioConfigSO` assets in `Resources/AudioConfigs/`.
9. **Expected Behaviour:** Distinct engine clips per vehicle class (small petrol, diesel ladder-frame SUV, V6/V8 off-roader) and a genuine subtle mechanical transmission clip (not `Impact_Thud`).
10. **Actual Observed Behaviour:** 13/13 configs point to `Engine_Loop_Placeholder` and `Impact_Thud`.
11. **Evidence:** `RESOURCES/AUDIOCONFIGS` audit output.
12. **Status:** `Confirmed` (Static asset inspection)
13. **Recommended Solution:** Clear `Impact_Thud` from `gearShiftClip` on all 13 configs and source/assign distinct engine loops for at least 3–4 vehicle classes.
14. **Dependencies:** `VehicleAudioController`, `VehicleAudioConfigSO`.
15. **Estimated Complexity:** `Medium`

### TRA-001
1. **Unique Issue ID:** `TRA-001`
2. **Category:** `TRA` (Traffic AI)
3. **Severity:** `P1 — High`
4. **Short Title:** `EncounterDirector.mapTrafficConfig` is `NULL` on 4 of 5 gameplay maps
5. **Detailed Description:** Even though all 5 `TrafficConfig_*.asset` files exist under `Assets/Resources/TrafficConfigs/`, only `UttarakhandRoute` has `TrafficConfig_Uttarakhand` assigned. `JoshimathBugyalRoute`, `DevprayagRoute`, `HaldwaniNainital`, and `HillDrive` all have `mapTrafficConfig = NULL`, causing inconsistent default fallback traffic behavior across maps.
6. **Exact Scenes / Assets:** `JoshimathBugyalRoute.unity`, `DevprayagRoute.unity`, `HaldwaniNainital.unity`, `HillDrive.unity`; `Assets/Resources/TrafficConfigs/TrafficConfig_*.asset`.
7. **Exact Location:** `EncounterDirector` component `mapTrafficConfig` serialized field.
8. **Reproduction Steps:** Inspect `EncounterDirector.mapTrafficConfig` in each of the 5 gameplay scenes.
9. **Expected Behaviour:** Every gameplay map references its dedicated `MapTrafficConfigSO`.
10. **Actual Observed Behaviour:** 4/5 scenes show `ED=True(NULL_CONFIG)`.
11. **Evidence:** Multi-scene audit output.
12. **Status:** `Confirmed` (Static scene inspection)
13. **Recommended Solution:** Assign each map's `TrafficConfig_*.asset` to `EncounterDirector.mapTrafficConfig` and add a `Resources.Load` fallback by scene name in `EncounterDirector.Awake()`.
14. **Dependencies:** `EncounterDirector`, `RoadData`, `PassingBayRegistry`.
15. **Estimated Complexity:** `Low`

### TRA-002
1. **Unique Issue ID:** `TRA-002`
2. **Category:** `TRA` (Traffic AI)
3. **Severity:** `P1 — High`
4. **Short Title:** Legacy `SingleLaneTrafficManager` coexists with `EncounterDirector` in `UttarakhandRoute` and `DevprayagRoute`, and zero `KinematicTrafficAgent`s spawned in 13s PlayMode test
5. **Detailed Description:** `UttarakhandRoute` and `DevprayagRoute` still contain active `SingleLaneTrafficManager` hierarchies (`TrafficPool_Root`) alongside `EncounterDirector`, creating architectural duplication and audio/memory overhead. Meanwhile, during a 13.06s live PlayMode check on `UttarakhandRoute`, `KinematicTrafficAgent` count remained `0` (stationary player may gate spawning or `RoadData` serialized fields may differ; requires driving verification).
6. **Exact Scenes / Scripts:** `UttarakhandRoute.unity`, `DevprayagRoute.unity`; `EncounterDirector.cs`, `SingleLaneTrafficManager.cs`.
7. **Exact Location:** `GameSystems/SingleLaneTrafficSystem` & root `EncounterDirector`.
8. **Reproduction Steps:** Inspect traffic managers in `UttarakhandRoute` and enter PlayMode for 13s.
9. **Expected Behaviour:** Single unified `EncounterDirector` manages all traffic; legacy manager removed or cleanly retired; oncoming/same-direction vehicles spawn reliably along the route.
10. **Actual Observed Behaviour:** `LegacySingleLaneMgr=1` in 2 maps; `KinematicAgents=0` after 13.06s stationary PlayMode.
11. **Evidence:** Multi-scene audit + Live PlayMode output (`Traffic Runtime: KinematicAgents=0, LegacySingleLaneCars=0`).
12. **Status:** `Confirmed` (Duplication confirmed; dynamic driving spawn `Not Tested`)
13. **Recommended Solution:** Remove/deactivate legacy `SingleLaneTrafficManager` pools in `UttarakhandRoute` and `DevprayagRoute`, verify `EncounterDirector` spawn conditions while driving, and inspect `RoadData` initialization.
14. **Dependencies:** `EncounterDirector`, `RoadData`, `PassingBayRegistry`.
15. **Estimated Complexity:** `Medium`

### TRA-003
1. **Unique Issue ID:** `TRA-003`
2. **Category:** `TRA` (Traffic AI)
3. **Severity:** `P1 — High`
4. **Short Title:** Oncoming Traffic OFF toggle does not despawn already-active oncoming vehicles and is absent from in-game Pause/Settings Drawer
5. **Detailed Description:** `EncounterDirector.IsOncomingTrafficEnabled` gates new oncoming spawns (`line 258`), and `MainMenuController` creates a toggle button in Main Menu Settings. However: (a) toggling OFF does not despawn already-active oncoming `KinematicTrafficAgent`s, and (b) `DriveHudController`'s in-game Settings Drawer does not expose the Oncoming Traffic toggle during gameplay.
6. **Exact Scripts:** `EncounterDirector.cs`, `DriveHudController.cs`, `MainMenuController.cs`.
7. **Exact Location:** `EncounterDirector.cs` L36–44, L258; `DriveHudController.cs` L72–90.
8. **Reproduction Steps:** Inspect `EncounterDirector.cs` and `DriveHudController.cs` Settings Drawer controls.
9. **Expected Behaviour:** Toggling Oncoming Traffic OFF both stops new oncoming spawns and cleanly despawns existing oncoming agents; toggle is accessible in both Main Menu Settings and in-game Settings Drawer.
10. **Actual Observed Behaviour:** Only Main Menu Settings has the button, and no live despawn loop executes on toggle OFF.
11. **Evidence:** Code inspection of `EncounterDirector.cs` & `DriveHudController.cs`.
12. **Status:** `Confirmed` (Static code inspection)
13. **Recommended Solution:** Add `DespawnAllOncomingAgents()` in `EncounterDirector` triggered when `IsOncomingTrafficEnabled` changes to `false`, and wire a toggle button into `DriveHudController`'s in-game Settings Drawer.
14. **Dependencies:** `EncounterDirector`, `DriveHudController`.
15. **Estimated Complexity:** `Low`

### PERF-001
1. **Unique Issue ID:** `PERF-001`
2. **Category:** `PERF` (Performance and Stability)
3. **Severity:** `P1 — High`
4. **Short Title:** Extreme vehicle mesh complexity (`JimnyCar` = 3,290 MeshRenderers; `FortunerCar` = 1.24M tris; 6 vehicles > 375k tris)
5. **Detailed Description:** Several player vehicle prefabs are unoptimized desktop/CAD models: `JimnyCar` has `3,290` individual `MeshRenderer`s (`1,790` on wheels alone!) and `602k` tris; `FortunerCar` has `1,239,901` tris (`329` MRs); `G63Car` has `764` MRs (`377k` tris); `AltoCar` has `696k` tris (`216` MRs); `GypsyCar` has `637k` tris; `SafariCar` has `502k` tris; `HiluxCar` has `428k` tris. On mid-range Android ARM64 GPUs, `JimnyCar`'s 3,290 draw calls and `FortunerCar`'s 1.24M triangles will cause severe frame drops, thermal throttling, and high RAM usage.
6. **Exact Prefabs:** `Assets/Resources/Vehicles/{JimnyCar,FortunerCar,G63Car,AltoCar,GypsyCar,SafariCar,HiluxCar,ScorpioNCar}.prefab`.
7. **Exact Location:** `VisualModel` sub-hierarchies of each prefab.
8. **Reproduction Steps:** Count `MeshRenderer` and `MeshFilter.sharedMesh.triangles` across `Resources/Vehicles/*.prefab`.
9. **Expected Behaviour:** Each mobile player vehicle stays under `< 80k` triangles and `< 30` MeshRenderers (batched by material, with LOD0/LOD1/LOD2).
10. **Actual Observed Behaviour:** Up to `1,239,901` triangles and `3,290` MeshRenderers on a single player car.
11. **Evidence:** Vehicle audit table (see `VEHICLE_AUDIT_MATRIX.md`).
12. **Status:** `Confirmed` (Static prefab measurement; Android FPS impact `Not Tested` on device)
13. **Recommended Solution:** Run `VehicleMeshBatcher` (combining submeshes per material while preserving wheel pivots and customization material slots) + decimate meshes > 100k tris via `MeshDecimatorAndLodUtility` or Blender, targeting `< 60k` tris and `< 25` MRs per car.
14. **Dependencies:** `WheelVisualBinder`, `CarCustomizationApplier`, `CarLightsController`.
15. **Estimated Complexity:** `High`

### PERF-002
1. **Unique Issue ID:** `PERF-002`
2. **Category:** `PERF` (Performance and Stability)
3. **Severity:** `P1 — High`
4. **Short Title:** Gameplay scenes have up to 5,751 MeshRenderers with 0 LODGroups and 7 Realtime Lights
5. **Detailed Description:** `UttarakhandRoute` contains `5,751` MeshRenderers, `0` `LODGroup`s, and `7` Realtime Lights; `HillDrive` has `4,826` MeshRenderers (`0` LODGroups); `HaldwaniNainital` has `3,441` MeshRenderers (`0` LODGroups); `DevprayagRoute` has `1,120` MeshRenderers (`0` LODGroups). Despite `MeshDecimatorAndLodUtility.cs` existing in Editor scripts, LODGroups have not been applied to scene environments. Combined with `HillDrive_URP_Asset` (`renderScale=0.95`, `msaa=2`, `shadowCascades=2`, `hdr=True`), Android draw-call and fill-rate budgets are heavily overloaded.
6. **Exact Scenes / Assets:** `UttarakhandRoute.unity`, `HillDrive.unity`, `HaldwaniNainital.unity`, `DevprayagRoute.unity`; `Assets/_Project/Settings/HillDrive_URP_Asset.asset`.
7. **Exact Location:** `MountainRoadRoot` (4,565 children in `UttarakhandRoute`) and roadside prop hierarchies.
8. **Reproduction Steps:** Count `MeshRenderer`, `LODGroup`, and non-baked `Light` components across all 5 gameplay scenes.
9. **Expected Behaviour:** Static roadside props/trees/rocks are statically batched or GPU-instanced with `LODGroup` culling; max 1–2 realtime lights active at once on mobile.
10. **Actual Observed Behaviour:** `0` LODGroups on 4 of 5 maps; up to `5,751` MeshRenderers and `7` realtime lights.
11. **Evidence:** Multi-scene static audit output.
12. **Status:** `Confirmed` (Static scene measurement; real-device FPS `Not Tested`)
13. **Recommended Solution:** Enable static batching / GPU instancing on repeated roadside props, add `LODGroup` culling to props/trees/signboards, cap realtime lights (convert non-essential lights to baked/emissive), and disable HDR on `BatterySaver30` / `Balanced60` presets.
14. **Dependencies:** `QualityPresetController`, `HillDrive_URP_Asset`.
15. **Estimated Complexity:** `Medium`

### CAM-001
1. **Unique Issue ID:** `CAM-001`
2. **Category:** `CAM` (Camera)
3. **Severity:** `P1 — High`
4. **Short Title:** FPV camera uses centered generic bounds formula (`x = 0.00`) instead of calibrated per-vehicle driver-seat offsets, and lacks visual verification across all 13 interiors
5. **Detailed Description:** `FixedAnchorCameraRig.SetTarget()` places the FPV camera mathematically at `(0, Clamp(maxY * 0.76, 1.18, 1.66), Clamp(maxZ * 0.36, 0.58, 1.05))`. On `GypsyCar` in PlayMode this evaluates to `(0.00, 1.66, 0.75)` — dead center rather than right-hand-drive (Indian) driver seat (`x ≈ +0.34`), and does not account for individual dashboard height, opaque windshield materials, A-pillar placement, or steering wheel alignment across the 13 distinct vehicle interiors.
6. **Exact Script / Assets:** `Assets/_Project/Scripts/Camera/FixedAnchorCameraRig.cs`; `CarSpecSO.cs`.
7. **Exact Location:** `FixedAnchorCameraRig.cs` lines 28–57.
8. **Reproduction Steps:** Inspect `FixedAnchorCameraRig.SetTarget()` and PlayMode `localAnchorOffset` on `GypsyCar`.
9. **Expected Behaviour:** Each of the 13 vehicles has an explicit, visually verified `fpvLocalOffset` and `fpvLocalEuler` stored in `CarSpecSO` (or a dedicated calibration component) placed at the true driver eye position with clear windscreen view and balanced dashboard framing.
10. **Actual Observed Behaviour:** Generic centered formula (`x = 0.00`) with zero per-vehicle calibration data and zero visual confirmation across 13 interiors.
11. **Evidence:** Code inspection + PlayMode check (`FPV Rig: localAnchorOffset=(0.00, 1.66, 0.75)`).
12. **Status:** `Confirmed` (Formula confirmed; visual interior clipping per vehicle `Not Tested` across all 13 cars)
13. **Recommended Solution:** Add `fpvEyeOffset` (`Vector3`) and `fpvEulerOffset` (`Vector3`) fields to `CarSpecSO`, calibrate all 13 vehicles visually in PlayMode, and verify glass transparency (`CarCustomizationApplier` / base glass materials) from inside the cabin.
14. **Dependencies:** `CarSpecSO`, `FixedAnchorCameraRig`, `CameraManager`, vehicle glass materials.
15. **Estimated Complexity:** `Medium`

### PROG-002
1. **Unique Issue ID:** `PROG-002`
2. **Category:** `PROG` (Progression and Gameplay Loop)
3. **Severity:** `P1 — High`
4. **Short Title:** `RouteProgressManager` logs `0f` km to `PlayerProgressionManager.AddDriveStats()`, breaking distance tracking and distance milestones
5. **Detailed Description:** On summit completion, `RouteProgressManager.cs` calls `prog.AddDriveStats(0f, ElapsedSeconds);` instead of passing the actual route distance driven (`_totalRouteLength / 1000f` or odometer delta), and never calls `MissionManager.Instance?.RecordDistance(...)`. Consequently, `TotalDistanceKm` stays permanently at `0.0` and `MissionType.DistanceMilestone` can never progress or complete.
6. **Exact Script:** `Assets/_Project/Scripts/Gameplay/RouteProgressManager.cs`
7. **Exact Location:** `RouteProgressManager.cs` lines 245–256.
8. **Reproduction Steps:** Inspect `RouteProgressManager.cs` lines 245–256.
9. **Expected Behaviour:** Driving accumulates real distance in km into `PlayerProgressionManager.TotalDistanceKm` and updates `MissionManager.RecordDistance()`.
10. **Actual Observed Behaviour:** Hardcoded `0f` passed on summit; no live distance accumulation during driving.
11. **Evidence:** Direct code inspection (`prog.AddDriveStats(0f, ElapsedSeconds);`).
12. **Status:** `Confirmed` (Static code inspection)
13. **Recommended Solution:** Pass actual route length/driven distance (e.g., `_totalDistance / 1000f` or incremental odometer tracking) to `AddDriveStats()` and invoke `MissionManager.Instance?.RecordDistance()`.
14. **Dependencies:** `RouteProgressManager`, `PlayerProgressionManager`, `MissionManager`.
15. **Estimated Complexity:** `Low`

---

## P2 — MEDIUM PRIORITY ISSUES

### VIS-002
1. **Unique Issue ID:** `VIS-002`
2. **Category:** `VIS` (Visual Quality)
3. **Severity:** `P2 — Medium`
4. **Short Title:** `Weather_RainVFX` and `Weather_SnowVFX` have `NULL` materials on 4 of 5 gameplay maps
5. **Detailed Description:** `GameSystems/Weather_RainVFX` and `Weather_SnowVFX` have `NULL` materials in `UttarakhandRoute`, `DevprayagRoute`, `HaldwaniNainital`, and `HillDrive`, causing missing/pink particle rendering when rain or snow weather activates.
6. **Exact Scenes:** `UttarakhandRoute.unity`, `DevprayagRoute.unity`, `HaldwaniNainital.unity`, `HillDrive.unity`.
7. **Exact Location:** `GameSystems/Weather_RainVFX`, `GameSystems/Weather_SnowVFX`.
8. **Reproduction Steps:** Audit `Renderer.sharedMaterials` across all 5 gameplay scenes.
9. **Expected Behaviour:** Both particle renderers reference valid URP transparent particle materials.
10. **Actual Observed Behaviour:** `BrokenMats=2 [Weather_RainVFX:NULL, Weather_SnowVFX:NULL]` on 4/5 maps.
11. **Evidence:** Multi-scene material audit output.
12. **Status:** `Confirmed` (Static scene inspection)
13. **Recommended Solution:** Assign valid URP `Particles/Unlit` rain streak and snow flake materials in all 4 scenes (or prefab).
14. **Dependencies:** `WeatherAndAtmosphereController`.
15. **Estimated Complexity:** `Low`

### VIS-003
1. **Unique Issue ID:** `VIS-003`
2. **Category:** `VIS` (Visual Quality)
3. **Severity:** `P2 — Medium`
4. **Short Title:** `CarLightsController.headlightBeams` use hardcoded `TharCar` coordinates `(-0.56, 1.05, 1.75)` across all 13 vehicles
5. **Detailed Description:** All non-Thar prefabs inherited `Headlight_L`/`Headlight_R` SpotLight positions `(-0.56, 1.05, 1.75)` from `TharCar`. On compact cars (`AltoCar`, `maxZ=1.75`, `maxY=1.46`) lights sit too high/at the bumper tip; on long trucks (`HiluxCar`, `maxZ=2.43`; `RaptorCar`, `maxZ=2.75`, `width=2.42`) the beams originate deep inside the engine bay, causing incorrect road illumination.
6. **Exact Prefabs:** All 12 non-Thar prefabs under `Assets/Resources/Vehicles/`.
7. **Exact Location:** Child transforms `Headlight_L` and `Headlight_R`.
8. **Reproduction Steps:** Inspect `Headlight_L.localPosition` on `BoleroCar`, `FortunerCar`, `ScorpioNCar`.
9. **Expected Behaviour:** Front SpotLight beams originate at each vehicle's actual left/right headlamp positions.
10. **Actual Observed Behaviour:** Identical `(-0.56, 1.05, 1.75)` across `TharCar`, `BoleroCar`, `FortunerCar`, `ScorpioNCar`.
11. **Evidence:** Prefab inspection (`first=Headlight_L(active=True,pos=(-0.56, 1.05, 1.75))`).
12. **Status:** `Confirmed` (Static prefab inspection)
13. **Recommended Solution:** Auto-align or prefab-bake `Headlight_L`/`R` positions to each vehicle's front headlamp bounds (`±x`, `y`, `maxZ`).
14. **Dependencies:** `CarLightsController`.
15. **Estimated Complexity:** `Low`

### VEH-002
1. **Unique Issue ID:** `VEH-002`
2. **Category:** `VEH` (Vehicle and Physics)
3. **Severity:** `P2 — Medium`
4. **Short Title:** Duplicate `CarSpec_*` folders (`Assets/_Project/Data/CarSpecs/` vs `Assets/Resources/CarSpecs/`) and `JimnyCar` prefab assigned wrong `CarSpec_Thar`
5. **Detailed Description:** There are 21 `CarSpecSO` assets split across two folders (`6` in `Assets/_Project/Data/CarSpecs/`, `15` in `Assets/Resources/CarSpecs/`), risking silent editing of unused specs. Meanwhile, `JimnyCar.prefab` has `CarSpec_Thar` serialized directly on `CarController`, while the other 12 prefabs have `carSpec = null` (relying solely on `PlayerVehicleSpawner` to override at runtime — so placing any prefab directly in a test scene uses wrong defaults).
6. **Exact Assets / Prefabs:** `Assets/_Project/Data/CarSpecs/*`, `Assets/Resources/CarSpecs/*`, `Assets/Resources/Vehicles/*.prefab`.
7. **Exact Location:** `CarController.carSpec` field.
8. **Reproduction Steps:** Find all `t:CarSpecSO` assets and inspect `CarController.carSpec` on all 13 vehicle prefabs.
9. **Expected Behaviour:** Single authoritative `CarSpecSO` per vehicle assigned directly on its prefab AND matching `VehicleCatalog.LoadCarSpec()`.
10. **Actual Observed Behaviour:** 21 duplicate assets; 12 prefabs `NO_SPEC`; `JimnyCar` assigned `CarSpec_Thar`.
11. **Evidence:** Asset and prefab audit output.
12. **Status:** `Confirmed` (Static inspection)
13. **Recommended Solution:** Consolidate to `Assets/Resources/CarSpecs/` only (remove/archive duplicates after checking references) and assign each vehicle's matching `CarSpecSO` directly to its prefab.
14. **Dependencies:** `VehicleCatalog`, `PlayerVehicleSpawner`, `CarController`.
15. **Estimated Complexity:** `Low`

### VEH-003
1. **Unique Issue ID:** `VEH-003`
2. **Category:** `VEH` (Vehicle and Physics)
3. **Severity:** `P2 — Medium`
4. **Short Title:** `CarController.cs` contains dual redundant drivetrain/gearbox methods (`UpdateGearAndReverseState` + `ApplyDriveAndBrakes` AND Stage A2 second block)
5. **Detailed Description:** `CarController.cs` (~1,100 lines) contains two separate gear/reverse/torque update blocks (lines 510–660 and lines 670–915), creating maintenance risk where fixes applied to one path can diverge from the active path. Also, `CarSpecSO` marks `reverseGearRatio` and `finalDriveRatio` as `// UNUSED` because `CarController` ignores them in favor of serialized defaults.
6. **Exact Scripts:** `Assets/_Project/Scripts/Vehicle/CarController.cs`, `CarSpecSO.cs`.
7. **Exact Location:** `CarController.cs` L510–660 vs L670–915; `CarSpecSO.cs` L35–36.
8. **Reproduction Steps:** Inspect `CarController.cs` lines 510–920 and `CarSpecSO.cs` lines 34–37.
9. **Expected Behaviour:** Single clean drivetrain pipeline that honors all `CarSpecSO` gear and final-drive ratios.
10. **Actual Observed Behaviour:** Legacy and Stage A2 drivetrain blocks coexist in the same 1,100-line MonoBehaviour, and two `CarSpecSO` ratio fields are dead/unused.
11. **Evidence:** Direct code inspection.
12. **Status:** `Confirmed` (Static code inspection)
13. **Recommended Solution:** Audit call sites of lines 510–660, remove dead legacy drivetrain code cleanly, and wire `carSpec.reverseGearRatio` / `carSpec.finalDriveRatio` into `ApplyCarSpec()`.
14. **Dependencies:** `CarController`, `CarSpecSO`.
15. **Estimated Complexity:** `Medium`

### TRA-004
1. **Unique Issue ID:** `TRA-004`
2. **Category:** `TRA` (Traffic AI)
3. **Severity:** `P2 — Medium`
4. **Short Title:** `RoadData` serialized fields show empty/uninspected waypoint structures across all 5 maps and full driving traffic encounters remain untested
5. **Detailed Description:** Static SerializedObject probing for `waypoints`/`samples` on `RoadData` returned `-1` (private/differently named serialized fields or runtime-built spline data). Combined with `KinematicAgents=0` in 13s stationary PlayMode on `UttarakhandRoute`, live narrow-road oncoming encounters, passing-bay yields, and deadlock recovery across all 5 maps are unverified.
6. **Exact Scripts / Scenes:** `RoadData.cs`, `EncounterDirector.cs`, `PassingBayRegistry.cs`; all 5 gameplay scenes.
7. **Exact Location:** `GameSystems/RoadData` & `EncounterDirector`.
8. **Reproduction Steps:** Inspect `RoadData` and drive through narrow segments on all 5 maps.
9. **Expected Behaviour:** `RoadData` holds valid continuous spline/road samples on all 5 maps; oncoming traffic spawns ahead, yields at passing bays without deadlocks, and despawns cleanly.
10. **Actual Observed Behaviour:** Live driving encounters not yet verified; `KinematicAgents=0` while stationary.
11. **Evidence:** Multi-scene inspection + PlayMode check.
12. **Status:** `Not Tested` (Live multi-map driving encounters unverified)
13. **Recommended Solution:** Inspect `RoadData.cs` internal structure, add an EditMode validation test verifying valid road spline length & passing bays on all 5 scenes, and conduct live PlayMode driving tests per map.
14. **Dependencies:** `TRA-001`, `TRA-002`.
15. **Estimated Complexity:** `Medium`

### UI-001
1. **Unique Issue ID:** `UI-001`
2. **Category:** `UI` (User Interface and Controls)
3. **Severity:** `P2 — Medium`
4. **Short Title:** Main Menu `EnsureOncomingTrafficToggleButton` assumes manual `anchoredPosition` offset (`-110f`) in Settings Drawer, and Gameplay HUD/Menu lack multi-aspect-ratio (16:9, 20:9, 4:3) PlayMode verification
5. **Detailed Description:** `MainMenuController.EnsureOncomingTrafficToggleButton()` positions the cloned Oncoming Traffic button via a hardcoded `-110f` Y offset below `toggleSteeringSideButton` without checking whether another Settings control occupies that spot. Additionally, `PositionHornOppositeSteering()` places `HornButton` at `(±130, 430)` in `CarInputProvider.Start()` without verifying whether `PedalsSideRoot` or `SafeAreaFitter` overlaps it on 20:9 notched phones or 4:3 tablets.
6. **Exact Scripts:** `MainMenuController.cs` L165–198; `CarInputProvider.cs` L86–97.
7. **Exact Location:** `MainMenuController.cs` L173–175; `CarInputProvider.cs` L91–96.
8. **Reproduction Steps:** Open Settings page in `MainMenu`, and inspect `HillDriveCanvas` controls across 16:9, 20:9, and 4:3 resolutions in Game View.
9. **Expected Behaviour:** Settings page uses a `VerticalLayoutGroup` so controls never overlap; `HornButton` sits inside safe-area bounds with clear separation from gas/brake/reverse/handbrake and steering across all aspect ratios.
10. **Actual Observed Behaviour:** Hardcoded pixel offsets with no automated or visual multi-aspect verification.
11. **Evidence:** Code inspection of `MainMenuController.cs` & `CarInputProvider.cs`.
12. **Status:** `Suspected` / `Not Tested` visually across 16:9, 20:9, 4:3
13. **Recommended Solution:** Convert `SetPanel` controls into a `VerticalLayoutGroup` container, verify `HornButton` inside `SafeAreaFitter` across 16:9 / 20:9 / 4:3, and add UI overlap assertions in PlayMode tests.
14. **Dependencies:** `MainMenu.unity`, `HillDriveCanvas.prefab`.
15. **Estimated Complexity:** `Low`

### TECH-001
1. **Unique Issue ID:** `TECH-001`
2. **Category:** `TECH` (Architecture and Technical Debt)
3. **Severity:** `P2 — Medium`
4. **Short Title:** Large unused/unoptimized raw vehicle model files (`Creta`, `SwiftDzire`, `Innova` = 195+ MB) and `Assets/_Recovery` (25.8 MB) bloat project repository and import times
5. **Detailed Description:** `Assets/_Project/Models/Vehicles/` contains huge raw source models for vehicles not even in the playable 13-car lineup (`Creta/creta_hp.fbx` 83.64 MB + `31.17 MB` single normal map, `SwiftDzire` 54.19 MB, `Innova` 26.69 MB) alongside massive raw FBX/OBJ files (`Gypsy` 92.32 MB, `Fortuner` 52.71 MB, `ScorpioN` 51.57 MB). While non-referenced assets outside `Resources` are mostly stripped from builds, `Creta`'s 31 MB normal map and huge FBX imports slow down Editor/CI drastically and risk accidental inclusion.
6. **Exact Paths:** `Assets/_Project/Models/Vehicles/{Gypsy,Creta,SwiftDzire,Fortuner,ScorpioN,Innova}`, `Assets/_Recovery/0 (1).unity`.
7. **Exact Location:** Project `Assets/` directory.
8. **Reproduction Steps:** Sort `Assets/` files by size descending.
9. **Expected Behaviour:** Production models are decimated with mobile-sized textures (`<= 1024px`, ASTC compressed); unused prototypes archived outside `Assets/`.
10. **Actual Observed Behaviour:** Top 10 raw vehicle files exceed `450 MB` on disk; `Assets/Resources` is `10.58 MB` (good, compact).
11. **Evidence:** Disk size audit (`Gypsy 92.32 MB`, `Creta 83.64 MB`, `SwiftDzire 54.19 MB`, `Fortuner 52.71 MB`, `ScorpioN 51.57 MB`).
12. **Status:** `Confirmed` (Disk size audit)
13. **Recommended Solution:** Audit texture import max-size/ASTC compression on all active vehicle textures and move unshipped prototype models out of `Assets/` only with user approval.
14. **Dependencies:** `PERF-001`.
15. **Estimated Complexity:** `Medium`

---

## P3 — LOW PRIORITY ISSUES

### AUD-004
1. **Unique Issue ID:** `AUD-004`
2. **Category:** `AUD` (Audio)
3. **Severity:** `P3 — Low`
4. **Short Title:** `Background_Ambient_Wind` GameObject has `AudioSource.clip = NULL` with `playOnAwake = true` on 4 of 5 maps
5. **Detailed Description:** `UttarakhandRoute`, `DevprayagRoute`, `HaldwaniNainital`, and `HillDrive` all contain a root `Background_Ambient_Wind` object with an `AudioSource` whose `clip` is `NULL` (`playOnAwake = true`, `loop = true`), redundant with `HimalayanAmbienceController`.
6. **Exact Scenes:** `UttarakhandRoute`, `DevprayagRoute`, `HaldwaniNainital`, `HillDrive`.
7. **Exact Location:** Root GameObject `Background_Ambient_Wind`.
8. **Reproduction Steps:** Inspect `Background_Ambient_Wind` in any of the 4 scenes.
9. **Expected Behaviour:** Environment ambience is managed cleanly by `HimalayanAmbienceController` without orphan null-clip `AudioSource`s.
10. **Actual Observed Behaviour:** Orphan `Background_Ambient_Wind (clip=NULL, playOnAwake=True)` present in 4 scenes.
11. **Evidence:** Multi-scene audit output.
12. **Status:** `Confirmed` (Static inspection)
13. **Recommended Solution:** Disable `playOnAwake` or remove orphan `Background_Ambient_Wind` once `HimalayanAmbienceController` wind clips are verified.
14. **Dependencies:** `HimalayanAmbienceController`.
15. **Estimated Complexity:** `Low`

### TECH-002
1. **Unique Issue ID:** `TECH-002`
2. **Category:** `TECH` (Architecture and Technical Debt)
3. **Severity:** `P3 — Low`
4. **Short Title:** Automated test suite covers only 2 static asset checks (`HillDriveCoreTests`), zero gameplay/scene/UI/traffic/audio regression tests
5. **Detailed Description:** Both EditMode and PlayMode test runners execute the exact same 2 static tests (`AllCarSpecs_HaveSufficientFuelAndValidGears`, `AllVehiclePrefabs_HavePhysicsAndControllers`). Because these tests did not check `CarLightsController` non-null renderers, `CarInputProvider` presence per scene, `EncounterDirector.mapTrafficConfig`, `Resources/Missions`, or dual `AudioSource` playback, all P0/P1 defects slipped through with "2/2 Passed".
6. **Exact Location:** `HillDrive.Tests.HillDriveCoreTests`.
7. **Reproduction Steps:** Run EditMode and PlayMode tests via Unity Test Runner.
8. **Expected Behaviour:** Comprehensive automated suite covering every scene's required components, light refs, traffic configs, audio setup, progression/mission loading, and runtime driving physics (forward, reverse, brake, steering).
9. **Actual Observed Behaviour:** Only 2 static tests exist.
10. **Evidence:** Unity Test Runner output (`2/2 Passed` identical tests in EditMode & PlayMode).
11. **Status:** `Confirmed`
12. **Recommended Solution:** Add EditMode scene/prefab integrity tests (catching `MAP-001`, `VIS-001`, `TRA-001`, `AUD-002`, `PROG-001`) and PlayMode driving tests (forward acceleration, signed reverse movement, gear shifts, light emission).
13. **Dependencies:** None.
14. **Estimated Complexity:** `Medium`

### TECH-003
1. **Unique Issue ID:** `TECH-003`
2. **Category:** `TECH` (Architecture and Technical Debt)
3. **Severity:** `P3 — Low`
4. **Short Title:** `QualitySettings` has 2 levels (`Mobile`, `PC`) while `QualityPresetController` manages 3 runtime presets (`BatterySaver30`, `Balanced60`, `HighFidelity60`) by mutating the shared URP asset directly
5. **Detailed Description:** `QualityPresetController.ApplyPreset()` directly modifies `urpAsset.shadowDistance`, `urpAsset.renderScale`, and `urpAsset.msaaSampleCount` on the shared `HillDrive_URP_Asset` asset (which dirties `Assets/_Project/Settings/HillDrive_URP_Asset.asset` in Editor PlayMode, explaining why `HillDrive_URP_Asset.asset` appeared modified in Git earlier!).
6. **Exact Script / Asset:** `QualityPresetController.cs` L68–95; `Assets/_Project/Settings/HillDrive_URP_Asset.asset`.
7. **Exact Location:** `QualityPresetController.cs` L68–105.
8. **Reproduction Steps:** Enter PlayMode in any gameplay scene → check `git status` → `HillDrive_URP_Asset.asset` is modified on disk.
9. **Expected Behaviour:** Switching quality presets switches between 3 dedicated `QualitySettings` URP pipeline assets (Low/Medium/High) without dirtying source assets in Git.
10. **Actual Observed Behaviour:** Shared URP asset is mutated in-place; only 2 QualitySettings levels (`Mobile`, `PC`) exist.
11. **Evidence:** `QualityPresetController.cs` code inspection + `QualityLevels: Mobile, PC` audit + earlier `git commit` showing dirty `HillDrive_URP_Asset.asset`.
12. **Status:** `Confirmed`
13. **Recommended Solution:** Create 3 dedicated `UniversalRenderPipelineAsset` presets (Low/Balanced/High) mapped to 3 `QualitySettings` levels and call `QualitySettings.SetQualityLevel(index, true)` instead of mutating the shared asset.
14. **Dependencies:** `QualityPresetController`, `PERF-002`.
15. **Estimated Complexity:** `Low`
