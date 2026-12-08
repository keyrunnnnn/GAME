# HILL DRIVE UTTARAKHAND — COMPLETE DEEP GAMEPLAY AUDIT

**Audit Date:** 2026-12-08  
**Project Path:** `D:\Unity\Projects\My project`  
**Unity Version:** `6000.6.11f1` | **Render Pipeline:** URP `17.6.0` | **Target:** Android ARM64 / IL2CPP  
**Audit Mode:** **ANALYSIS ONLY** (Zero scripts, scenes, prefabs, materials, or settings modified)

---

## 1. Executive Summary
**Hill Drive Uttarakhand** has an ambitious foundation: 5 distinct Himalayan mountain scenes, 13 drivable Indian/off-road vehicle prefabs, a unified spline traffic architecture (`EncounterDirector`), vehicle customization, thermal/fuel/surface systems, and a backend economy/mission framework.

However, independent static inspection, asset profiling, and live PlayMode diagnostics reveal that **the game is NOT yet release-ready or fully playable across all advertised content**. Earlier audit passes reported systems as "verified" solely because scripts existed or 2 minimal static tests passed — masking **5 P0 Critical blockers** and **9 P1 High defects**, including an **undrivable map (`JoshimathBugyalRoute` missing `CarInputProvider`)**, **completely broken brake lights & headlight lens glow on 12 of 13 vehicles**, **two overlapping engine loops playing at conflicting pitches simultaneously**, **baked `HornAudio (playOnAwake=true)` blasting on map load**, **0 mission assets & zero progression UI**, and **severe Android GPU hazards (`1.24M`-triangle `FortunerCar`, `3,290`-MeshRenderer `JimnyCar`, and `5,751` MeshRenderers with `0` LODGroups in `UttarakhandRoute`)**.

---

## 2. Overall Game Quality Assessment
- **Core Concept & Visual Identity:** Strong (authentic Uttarakhand mountain routes, iconic Indian SUV lineup, appealing 3D showcase turntable).
- **Technical & Gameplay Execution:** **Early Beta / Prototype-to-Alpha Quality** due to disconnected systems (backend without UI, assets existing without scene wiring, legacy + new systems running simultaneously) and unoptimized desktop-grade 3D meshes.
- **Current Playability Verdict:** **NOT READY FOR RELEASE.** Fixing the Phase A–D roadmap items is mandatory before building a release candidate APK.

---

## 3. Critical Gameplay Issues (P0)
1. **`MAP-001` (Confirmed Static):** `JoshimathBugyalRoute.unity` has **zero `CarInputProvider`** components — player vehicles spawned on this map cannot receive driving input.
2. **`VIS-001` (Confirmed in PlayMode):** On **12 of 13 vehicles**, `CarLightsController`'s serialized `headlightRenderers` (6), `brakeLightRenderers` (4), and `reverseLightRenderers` (2) arrays are filled entirely with `null` references, bypassing `AutoDiscoverRenderersIfEmpty()`. Live PlayMode confirmed `headArr=6(nonNull=0), brakeArr=4(nonNull=0)` on `GypsyCar`.
3. **`VEH-001` (Confirmed Static):** `FortunerCar.prefab` has **fused/unbound front wheels** (`Fused/incomplete wheels (0,0,2,2) — needs model fix`) and **`1,239,901` triangles**.
4. **`AUD-001` (Confirmed in PlayMode):** **Two competing engine loops** (`VehicleAudioController` pitch `0.82` + legacy `CarEffectsController/Audio_Engine` pitch `0.72`) play `Engine_Loop_Placeholder` simultaneously on every player vehicle.
5. **`PROG-001` (Confirmed Static):** `Assets/Resources/Missions/` contains **`0` mission assets**, and Coins, XP, Level, Missions, and Vehicle Unlocks have **zero UI** in Main Menu or Gameplay HUD.

---

## 4. Vehicle and Physics Findings
- **Catalog:** 13 available prefabs in `Assets/Resources/Vehicles/` (`DefenderCar` & `IsuzuCar` preserved as `IsAvailable=false`).
- **Specs & Handling (`VEH-002`, `VEH-003`):** `PlayerVehicleSpawner` loads per-vehicle `CarSpecSO` from `Assets/Resources/CarSpecs/` at runtime, providing real mass/torque/speed differentiation. However, 6 duplicate `CarSpec_*` assets exist in `Assets/_Project/Data/CarSpecs/`, 12 prefabs have `carSpec=null`, and `JimnyCar` has `CarSpec_Thar` serialized directly. `CarController.cs` (~1,100 lines) carries two redundant drivetrain/gearbox code blocks, and `CarSpecSO.reverseGearRatio` & `finalDriveRatio` are marked `// UNUSED`.
- **Wheels & Suspension (`VEH-001`, `PERF-001`):** `WheelVisualBinder` + `CarController.SyncAllWheelVisuals()` cleanly separate steering (Y) and axle spin (X) on 12/13 vehicles (runtime-verified on `GypsyCar`), but **`FortunerCar` front wheels fail to bind `(0,0,2,2)`**, and **`JimnyCar` splits its 4 wheels into `1,790` individual `MeshRenderer`s**.
- **Reverse Fix Status:** The root cause of Reverse driving forward (`CarController` clearing `IsReversing` on first throttle frame) was patched via `ReverseButtonHeld`, **but live signed backward movement across all 13 vehicles remains `NOT TESTED`**.
- **See:** `VEHICLE_AUDIT_MATRIX.md` for full 13-vehicle metrics.

---

## 5. Map and Road Findings
- **Build Settings:** All 6 scenes (`MainMenu` + 5 gameplay routes) are enabled. Zero missing scripts across all 6 scenes.
- **Confirmed Map Defects:**
  - `JoshimathBugyalRoute`: Missing `CarInputProvider` (`MAP-001`, **P0**); `EncounterDirector.mapTrafficConfig = NULL`.
  - `UttarakhandRoute`: `5,751` MeshRenderers, `0` LODGroups, `7` realtime lights (`PERF-002`), `2` null weather VFX materials (`VIS-002`), `6` `playOnAwake` AudioSources including 2 `HornAudio` (`AUD-002`), duplicate `SingleLaneTrafficManager` (`TRA-002`).
  - `DevprayagRoute`: `EncounterDirector.mapTrafficConfig = NULL` (`TRA-001`), duplicate `SingleLaneTrafficManager` (`TRA-002`), `2` null weather VFX materials, `4` `playOnAwake` AudioSources including 2 `HornAudio`.
  - `HaldwaniNainital`: `3,441` MeshRenderers, `0` LODGroups, `NULL_CONFIG` traffic, `2` null weather VFX materials.
  - `HillDrive`: `4,826` MeshRenderers, `0` LODGroups, `NULL_CONFIG` traffic, `2` null weather VFX materials.
- **Critical Honesty Note:** **None of the 5 maps have completed a verified start-to-finish driving traversal** (`NOT TESTED`). Road continuity, hidden terrain holes, collider gaps, bridge joints, hairpin navigability, and summit trigger reachability remain unverified by live driving.
- **See:** `MAP_AUDIT_MATRIX.md`.

---

## 6. Traffic AI Findings
- **Architecture:** Unified `EncounterDirector`, `KinematicTrafficAgent`, `RoadData`, `PassingBayRegistry`, and 5 `TrafficConfig_*.asset` files exist.
- **Confirmed Defects:**
  - **`TRA-001` (P1):** 4 of 5 maps leave `EncounterDirector.mapTrafficConfig = NULL`.
  - **`TRA-002` (P1):** Legacy `SingleLaneTrafficManager` (`TrafficPool_Root`) still lives in `UttarakhandRoute` and `DevprayagRoute`; live 13s stationary PlayMode on `UttarakhandRoute` showed `KinematicAgents = 0`.
  - **`TRA-003` (P1):** `EncounterDirector.IsOncomingTrafficEnabled` gates new oncoming spawns and has a Main Menu Settings toggle, but **does not despawn already-active oncoming agents on toggle OFF** and **has no in-game Pause/Settings toggle**.
  - **`TRA-004` (Not Tested):** Live narrow-road encounters, passing-bay yielding, and deadlock recovery across all 5 maps are `NOT TESTED`.

---

## 7. Camera Findings
- **FPV (`CAM-001` — P1):** `FixedAnchorCameraRig.SetTarget()` computes a rotation-independent bounds formula with `nearClipPlane = 0.08f`. In PlayMode on `GypsyCar`, this yielded `localAnchorOffset = (0.00, 1.66, 0.75)` — dead-center (`x=0`) rather than right-hand-drive driver seat, with zero per-vehicle calibration data in `CarSpecSO` and **zero visual interior verification across all 13 vehicles**.
- **Third-Person Chase Camera:** `ChaseCameraController` is present across all 5 maps, but mountain-wall collision avoidance and hairpin/steep-slope visibility are `NOT TESTED` in live driving.

---

## 8. UI and Control Findings
- **Main Menu:** Right-side `FloatingMenuPanel` now uses a `VerticalLayoutGroup` (5 buttons in required order), and `RouteSelectionDrawer` / `SetPanel` are full-screen opaque pages with `< BACK` navigation and 5 route cards.
- **Confirmed / Suspected UI Defects (`UI-001`, `PROG-001`):**
  - `MainMenuController.EnsureOncomingTrafficToggleButton()` positions its cloned button with a manual `-110f` Y offset instead of a `VerticalLayoutGroup` (`UI-001`).
  - `CarInputProvider.PositionHornOppositeSteering()` hardcodes `(±130, 430)` without safe-area/pedal-overlap verification across `16:9`, `20:9`, and `4:3` (`UI-001`).
  - Zero Coin/XP/Level/Mission/Vehicle-Unlock UI (`PROG-001`).
  - Live interactive click-through, multitouch steering + horn + pedals, and 3-aspect-ratio visual checks remain `NOT TESTED`.

---

## 9. Audio Findings
- **Single `AudioListener` Verified:** Every scene has exactly `1` `AudioListener` (PASS).
- **Confirmed Audio Defects:**
  - **`AUD-001` (P0 — Reproduced in PlayMode):** Dual overlapping `Engine_Loop_Placeholder` loops on every vehicle (`VehicleAudioController` + legacy `CarEffectsController`).
  - **`AUD-002` (P1 — Confirmed Static):** Scene-baked `TrafficPool_Root/*/HornAudio` (`Horn_Pahadi`) and `TharCar/Audio_Engine` have `playOnAwake = true` in `UttarakhandRoute` & `DevprayagRoute`, causing unwanted startup/pool-activation horn & engine sounds.
  - **`AUD-003` (P1 — Confirmed Static):** All 13 `AudioConfig_*.asset` files reuse the single clip `Engine_Loop_Placeholder` and assign `Impact_Thud` as `gearShiftClip` (root cause of the breaking-stick gear-shift sound; `VehicleAudioController` now uses pitch-dip instead, but the clip reference remains dirty and all 13 cars sound like pitch-shifted clones).
  - **`AUD-004` (P3 — Confirmed Static):** Orphan `Background_Ambient_Wind` (`clip=NULL`, `playOnAwake=true`) in 4 scenes.

---

## 10. Visual Findings
- **Vehicle Lights (`VIS-001` P0, `VIS-003` P2):** 12/13 vehicles have all-null brake/headlight renderer arrays (0 glowing lenses at runtime) and Thar-hardcoded SpotLight positions `(-0.56, 1.05, 1.75)`.
- **Weather VFX (`VIS-002` P2):** `Weather_RainVFX` and `Weather_SnowVFX` have `NULL` materials in 4/5 maps.
- **Customization (`CarCustomizationApplier`):** Plate rotation-independent bounds, raised/larger rear window text, URP Transparent window tint, fender targets, and expanded grille matching were implemented in code, but **visual appearance across all 13 vehicles is `NOT TESTED`**.

---

## 11. Progression Findings
- **Backend Ready, Player Experience Empty (`PROG-001` P0, `PROG-002` P1):**
  - `PlayerProgressionManager` (versioned JSON save, legacy star migration, starter vs priced vehicles) and `MissionManager` exist in C#, and `RouteProgressManager` awards summit Coins/XP.
  - **HOWEVER:** `Resources/Missions/` has `0` mission assets, `RouteProgressManager` passes `0f` km to `AddDriveStats()`, and there is **no UI anywhere** showing Coins, XP, Level, Missions, or Vehicle Unlocks. Players have no visible progression loop.

---

## 12. Performance Findings (Android ARM64 / IL2CPP)
- **Build Target Confirmed:** Android ARM64, IL2CPP, `minSDK=26`, `targetSDK=36`; `Assets/Resources` is compact (`10.58 MB`).
- **Major Android Perf Hazards:**
  - **`PERF-001` (P1):** Unoptimized player vehicle meshes — `FortunerCar` (`1,239,901` tris), `JimnyCar` (`3,290` MeshRenderers, `602k` tris), `AltoCar` (`696k` tris), `GypsyCar` (`637k` tris), `G63Car` (`764` MRs, `377k` tris), `SafariCar` (`502k` tris), `HiluxCar` (`428k` tris).
  - **`PERF-002` (P1):** `UttarakhandRoute` (`5,751` MRs, `0` LODGroups, `7` realtime lights), `HillDrive` (`4,826` MRs, `0` LODGroups), `HaldwaniNainital` (`3,441` MRs, `0` LODGroups).
  - **`TECH-001` (P2):** `450+ MB` of unoptimized/unused raw FBX/OBJ/PNG source assets in `Assets/_Project/Models/Vehicles/` (including unshipped `Creta` `83.6 MB` + `31.2 MB` single normal map, `SwiftDzire` `54.2 MB`, `Innova` `26.7 MB`).
  - **`TECH-003` (P3):** `QualityPresetController` mutates the shared `HillDrive_URP_Asset` (`renderScale=0.95`, `msaa=2`, `shadowCascades=2`, `hdr=True`) directly instead of switching between 3 clean `QualitySettings` assets.
- **Required Real-Device Measurements (`NOT TESTED`):** 15-minute thermal/FPS pacing trace on mid-range Android (Snapdragon 6/7-series), GPU frame time per map, PSS memory peak with `FortunerCar`/`JimnyCar`, and scene load times.

---

## 13. Newly Discovered Problems (Not Previously Reported)
1. `MAP-001` (P0): `JoshimathBugyalRoute` missing `CarInputProvider` completely.
2. `VIS-001` (P0): All 12 non-Thar vehicles have length-6/4/2 arrays of `null` light renderers silently disabling `AutoDiscoverRenderersIfEmpty()`.
3. `AUD-001` (P0): Dual competing engine audio loops (`VehicleAudioController` + `CarEffectsController`) running simultaneously at different pitches.
4. `AUD-002` (P1): Baked `TrafficPool_Root/*/HornAudio (playOnAwake=true)` as the exact cause of unwanted startup/traffic horn blasts.
5. `AUD-003` (P1): `Impact_Thud` assigned as `gearShiftClip` on all 13 `AudioConfig`s and 13/13 vehicles sharing a single `Engine_Loop_Placeholder` clip.
6. `VEH-001` + `PERF-001` (P0/P1): `FortunerCar` `1.24M` tris + fused front wheels `(0,0,2,2)`; `JimnyCar` `3,290` MeshRenderers (`1,790` on wheels alone) + wrong `CarSpec_Thar`.
7. `PROG-001` + `PROG-002` (P0/P1): `0` mission assets in `Resources/Missions/` and `AddDriveStats(0f, ...)` breaking distance tracking.
8. `TRA-001` + `TRA-002` (P1): 4/5 maps have `EncounterDirector.mapTrafficConfig = NULL`, and legacy `SingleLaneTrafficManager` still coexists in 2 scenes.
9. `TECH-003` (P3): `QualityPresetController` mutating shared `HillDrive_URP_Asset` on disk in Editor PlayMode.

---

## 14. Unverified Assumptions (Prior Reports vs Evidence)
- *"Brake lights & headlight glow work on all 13 vehicles"* → **DISPROVEN** (`VIS-001`: 0 non-null renderers on 12/13 cars).
- *"Audio system is upgraded across 13 vehicles"* → **DISPROVEN** (`AUD-001`: dual competing loops; `AUD-003`: 1 shared placeholder clip).
- *"Step 07 LODs & visual optimization verified across 5 maps"* → **DISPROVEN** (`PERF-002`: `0` LODGroups on 4 of 5 maps; `VIS-002`: null weather VFX materials on 4 of 5 maps).
- *"Step 05 Progression & Missions ready"* → **DISPROVEN** (`PROG-001`: `0` mission assets, zero UI).
- *"2/2 EditMode & PlayMode tests pass = game is healthy"* → **INSUFFICIENT** (`TECH-002`: both are identical static checks).

---

## 15. Missing Gameplay Systems / Polish Gaps
- Visible Coin / XP / Level / Mission / Vehicle Unlock UI (`PROG-001`).
- In-game Pause/Settings Oncoming Traffic toggle (`TRA-003`).
- Dedicated per-vehicle FPV calibration data (`CAM-001`).
- Distinct engine audio recordings per vehicle class (`AUD-003`).
- Comprehensive automated scene/prefab/driving regression test suite (`TECH-002`).
- Mini-map / turn-by-turn navigation aid & onboarding tutorial *(Design Recommendation)*.

---

## 16. Prioritized Issue Register
See full 24-issue register with all 15 required fields in [ISSUE_REGISTER.md](file:///D:/Unity/Projects/My%20project/Documentation/DEEP_GAMEPLAY_AUDIT/ISSUE_REGISTER.md).

---

## 17. Recommended Development Roadmap
See dependency-ordered 5-phase plan in [RECOMMENDED_DEVELOPMENT_ROADMAP.md](file:///D:/Unity/Projects/My%20project/Documentation/DEEP_GAMEPLAY_AUDIT/RECOMMENDED_DEVELOPMENT_ROADMAP.md).

---

## 18. Tests Actually Performed
- **Multi-Scene Static Audit (All 6 Scenes):** Hierarchy, `BuildSettings`, `MeshRenderer`/`LODGroup`/`Light` counts, Missing Scripts, Broken Materials, `AudioListener`s, `AudioSource.playOnAwake` owners, Traffic/Input/HUD/Progression component wiring.
- **Full 13-Vehicle Prefab & Asset Audit:** Triangle counts, MeshRenderer counts, `CarSpecSO` assignments, `WheelVisualBinder` status, `CarLightsController` serialized slots, `VehicleAudioConfigSO` clip audit, and disk size audit.
- **Unity Automated Tests:** `EditMode` (`2/2 Passed`), `PlayMode` (`2/2 Passed` — `HillDriveCoreTests`).
- **Live PlayMode Diagnostic (`UttarakhandRoute`, 13.06s):** Verified spawn stability (`GypsyCar` grounded), reproduced dual competing engine audio (`AUD-001`), reproduced all-null `CarLightsController` renderers (`VIS-001`), checked `DriveHudController` bindings (`thermal=True, chock=True, tyre=True`), checked `FPV Rig` offset `(0.00, 1.66, 0.75)`, and observed `KinematicAgents = 0` while idle.

---

## 19. Tests Not Performed (`NOT TESTED`)
- Continuous manual start-to-finish driving traversal on any of the 5 gameplay maps (road gaps, terrain clipping, hairpins, bridges, checkpoints, summit completion).
- Live driving tests of reverse direction, wheel wobble, steering curves, and braking across all 13 vehicles.
- Visual PlayMode inspection of FPV cabin framing & glass transparency across all 13 vehicles.
- Visual PlayMode inspection of all 9 Vehicle Customization categories across all 13 vehicles.
- Live oncoming traffic encounters, passing-bay yielding, and deadlock recovery across all 5 maps.
- Multi-aspect-ratio (`16:9`, `20:9`, `4:3`) UI click-through and touch overlap checks.
- Physical Android ARM64 device installation, multitouch controls, audio latency, memory, thermal throttling, and FPS profiling.

---

## 20. Final Readiness Assessment
- **Readiness Verdict:** **NOT READY FOR RELEASE (5 P0 Blockers, 9 P1 Defects).**
- **Next Recommended Action:** Review and approve **Phase A** of `RECOMMENDED_DEVELOPMENT_ROADMAP.md` (`MAP-001`, `AUD-001`, `AUD-002`, `VIS-001`, `VIS-003`, `VEH-001`, `VEH-002`) before proceeding to full 5-map driving verification and Android optimization.
