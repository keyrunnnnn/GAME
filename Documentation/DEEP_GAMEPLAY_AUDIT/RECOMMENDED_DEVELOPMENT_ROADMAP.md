# HILL DRIVE UTTARAKHAND — RECOMMENDED DEVELOPMENT ROADMAP

Ordered strictly by **player impact, technical dependencies, and risk reduction** — fixing core playability, audio/visual regressions, and performance hazards before cosmetic polish or APK release.

---

## PHASE A — CRITICAL PLAYABILITY & RUNTIME BLOCKERS (P0)
*Goal: Make every map drivable, every vehicle's core feedback functional, and stop competing audio/broken lights.*

1. **Fix `MAP-001` (`JoshimathBugyalRoute` Missing `CarInputProvider`):**
   - Add `CarInputController` (`CarInputProvider`) to `JoshimathBugyalRoute.unity` and bind all HUD touch controls + `CameraManager` + `RouteProgressManager`.
   - *Dependency:* Unblocks all PlayMode testing on `JoshimathBugyalRoute`.
2. **Fix `AUD-001` + `AUD-002` (Dual Engine Audio & Startup Horn/Engine Blasts):**
   - Silence/disable `CarEffectsController.engineAudio` when `VehicleAudioController` is active; set `playOnAwake = false` on all 13 vehicle prefabs, all `TrafficPool_Root/*/HornAudio` & `Audio_Engine` sources, and `Background_Ambient_Wind` (`AUD-004`).
   - Disable scene-baked `existingCar.gameObject.SetActive(false)` immediately before `Destroy()` in `PlayerVehicleSpawner.Awake()`.
3. **Fix `VIS-001` + `VIS-003` (Broken Brake Lights & Headlight Glow on 12/13 Cars):**
   - Change `CarLightsController.AutoDiscoverRenderersIfEmpty()` to count **non-null** renderers instead of array length, strip all-null cloned arrays from the 12 prefabs, and auto-position `Headlight_L`/`R` SpotLights from each vehicle's bounds.
4. **Fix `VEH-001` (`FortunerCar` Fused Front Wheels) & Verify `VEH-002` (`CarSpecSO` Consolidation):**
   - Separate/bind `FortunerCar` FL/FR wheels (and decimate its 1.24M mesh).
   - Remove duplicate `Assets/_Project/Data/CarSpecs/` after verifying references and assign each vehicle's own `CarSpecSO` on its prefab (fixing `JimnyCar` using `CarSpec_Thar`).

---

## PHASE B — TRAFFIC UNIFICATION & FULL 5-MAP PLAYABILITY (P1)
*Goal: Consistent traffic behavior across all 5 maps + genuine start-to-finish route verification.*

5. **Fix `TRA-001` + `TRA-002` + `TRA-003` (Traffic Consistency & Oncoming Toggle):**
   - Assign `TrafficConfig_*.asset` to `EncounterDirector.mapTrafficConfig` in all 4 `NULL_CONFIG` scenes (+ automatic `Resources.Load` fallback).
   - Retire/remove legacy `SingleLaneTrafficManager` hierarchies from `UttarakhandRoute` and `DevprayagRoute`.
   - Add `DespawnAllOncomingAgents()` on toggle OFF and add Oncoming Traffic toggle to in-game `DriveHudController` Settings Drawer.
6. **Execute Live Start-to-Finish Driving Audits (All 5 Maps — `TRA-004`):**
   - Perform actual PlayMode driving verification of road colliders, steep climbs, hairpin turns, passing bays, traffic encounters, checkpoints, fuel pickups, and summit triggers on all 5 maps (`UttarakhandRoute`, `DevprayagRoute`, `HaldwaniNainital`, `HillDrive`, `JoshimathBugyalRoute`).

---

## PHASE C — DRIVING FEEL, FPV CALIBRATION & AUDIO DEPTH (P1/P2)
*Goal: Make every vehicle feel and sound distinct and visually immersive from the driver's seat.*

7. **Fix `CAM-001` (Per-Vehicle FPV Calibration Across All 13 Vehicles):**
   - Add `fpvEyeOffset` and `fpvEulerOffset` to `CarSpecSO`, calibrate right-hand-drive driver seat view visually in PlayMode for all 13 vehicles, and verify transparent windscreen visibility from inside every cabin.
8. **Fix `VEH-003` (Clean Up `CarController` Dual Drivetrain Blocks):**
   - Remove dead legacy drivetrain path in `CarController.cs`, honor `CarSpecSO.reverseGearRatio` & `finalDriveRatio`, and run live driving verification of reverse, steering curves, braking, and wheel rotation on all 13 vehicles.
9. **Fix `AUD-003` (Distinct Engine Audio & Clean Gear Shift Configs):**
   - Clear `Impact_Thud` from `gearShiftClip` on all 13 `AudioConfig_*.asset` files and assign distinct engine loop clips across vehicle classes (compact petrol, ladder-frame diesel SUV, V6/V8 off-roader).
10. **Fix `VIS-002` (Weather Rain & Snow VFX Materials):**
    - Assign valid URP particle materials to `Weather_RainVFX` and `Weather_SnowVFX` on all 4 affected scenes.

---

## PHASE D — PROGRESSION LOOP, UI POLISH & ANDROID PERFORMANCE (P0/P1)
*Goal: Connect the backend economy to players and hit smooth 30–60 FPS on mid-range Android devices.*

11. **Fix `PROG-001` + `PROG-002` (Missions Assets, Distance Tracking & Progression UI):**
    - Create 6–8 `MissionConfigSO` assets in `Assets/Resources/Missions/`.
    - Fix `RouteProgressManager` to log actual driven km (`AddDriveStats` + `MissionManager.RecordDistance`).
    - Wire non-intrusive Coin/XP/Level HUD pill, Missions panel, Vehicle Unlock/Purchase button state in `MainMenuController`, and summit reward breakdown in `DriveHudController`.
12. **Fix `UI-001` (Settings Layout & Multi-Aspect HUD Verification):**
    - Convert `SetPanel` in `MainMenu.unity` to a `VerticalLayoutGroup`; visually test Main Menu, Route Selector, Customize Panel, and Gameplay HUD (`HornButton`, steering, pedals) at `16:9`, `20:9`, and `4:3`.
13. **Fix `PERF-001` + `PERF-002` + `TECH-003` (Android GPU/Draw-Call Optimization):**
    - Batch & decimate high-poly/high-MR player vehicles (`JimnyCar` 3,290 MRs → `< 25` MRs; `FortunerCar` 1.24M tris → `< 60k` tris; `AltoCar`, `GypsyCar`, `SafariCar`, `HiluxCar`, `G63Car`, `ScorpioNCar` → `< 80k` tris).
    - Apply static batching / GPU instancing + `LODGroup` culling across `UttarakhandRoute`, `HillDrive`, `HaldwaniNainital`, and `DevprayagRoute`; reduce realtime lights in `UttarakhandRoute` from `7` to `<= 2`.
    - Replace shared URP asset mutation in `QualityPresetController` with 3 clean `QualitySettings` URP assets (Low/Balanced/High).

---

## PHASE E — AUTOMATED REGRESSION SUITE & REAL ANDROID DEVICE QA
*Goal: Prevent regressions permanently and validate on real Android hardware.*

14. **Fix `TECH-002` (Expand Automated Tests):**
    - Add EditMode integrity tests (checking all 5 scenes for `CarInputProvider`, `EncounterDirector.mapTrafficConfig`, `0` broken materials, `0` unintended `playOnAwake` horns/engines, non-null light renderers, `Resources/Missions` > 0) and PlayMode physics tests (forward drive, signed reverse drive, gear shifts).
15. **Final Consolidated Android APK & Real-Device Profiling:**
    - Build final ARM64/IL2CPP APK and profile on a physical mid-range Android device (frame pacing, thermal throttling over 15 min, RAM footprint, multitouch steering + horn + gas/brake/reverse, audio mix, and full start-to-finish runs on all 5 maps).
