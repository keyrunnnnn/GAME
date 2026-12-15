# 04. Known Issues, Tech Debt & Assets

**Last Updated:** 2026-12-08 (fix/autopilot-all-v2 + LODGroup Retrofit, APK 191.27 MB @ 19:30:14)

---

# 09 â€” Known Issues, Resolved Defects & Next Roadmap

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) â€” `PERF-001`, `PERF-002` (prefab scenes), `A1`, `A2`, `A3` resolved; `D1-D4`, `C1-C4`, `E2` remain open.

---

## 1. Resolved Defects (Dec 8, 2026 â€” Steps 05â€“08, Points 01â€“10 & Autopilot Stabilization)
- **Resolved (`MAP-001` â€” P0):** Added & wired missing `CarInputController` (`CarInputProvider`) in `JoshimathBugyalRoute.unity`.
- **Resolved (`GameplayTestMode` â€” P0):** Switched `CleanRoad` default from `true` to opt-in `false` (`HD_CleanRoad_Master_v2`) so Traffic, Roadblocks, and Hazards actually run in Editor & Dev builds.
- **Resolved (`VIS-001` & `VIS-003` â€” P0):** Fixed `CarLightsController.AutoDiscoverRenderersIfEmpty()` to check non-null renderers, stripped all-null cloned light arrays from 12 non-Thar prefabs, and auto-aligned `Headlight_L`/`R` beams (`headNonNull=2/2, brakeNonNull=4/4` live verified).
- **Resolved (`AUD-001`, `AUD-002`, `AUD-003`, `AUD-004` â€” P0/P1):** Eliminated dual competing engine loops (`PlayingCarAudioCount=1`), cleared `Impact_Thud` from all 13 `AudioConfig_*.asset` files + replaced with smooth RPM pitch-dip shifts, disabled `playOnAwake` across all 6 scenes / 13 vehicle prefabs / 19 traffic prefabs (`PoA=0`), deactivated baked `existingCar` before `Destroy()`, and added `2.0s` startup collision audio guard.
- **Resolved (`VEH-001` & `VEH-002` â€” P0/P2):** Fixed `FortunerCar` front wheel binding (`bound=True, 10,10,10,10 meshes` live verified), eliminated wheel vertical wobble (`CarController.SyncAllWheelVisuals`), and assigned matching `CarSpecSO` directly on all 13 prefabs (fixed `JimnyCar`).
- **Resolved (`Point 05` â€” P0):** Added `CarController.ReverseButtonHeld` so holding Reverse drives backward instead of canceling on frame 1.
- **Resolved (`TRA-001`, `TRA-002`, `TRA-003` â€” P1):** Wired `TrafficConfig_*.asset` + `19` traffic prefabs onto `EncounterDirector` on all 5 maps, deactivated legacy `SingleLaneTrafficManager` on `UttarakhandRoute` & `DevprayagRoute`, stripped stray `CarController`/`SurfaceDetector` from `Traffic_Alto.prefab`, added live `DespawnAllOncomingAgents()` (`4 -> 0` verified) + Main Menu & in-game toggles.
- **Resolved (`PROG-001` & `PROG-002` â€” P0/P1):** Created 6 `MissionConfigSO` assets in `Resources/Missions/`, added live 100m odometer tracking in `RouteProgressManager`, added top-left `ProgressionHudBar` + `MissionsPopup` + `OWNED/LOCKED` badges in `MainMenuController`, and added Summit Coin/XP/Level display in `DriveHudController`.
- **Resolved (`VIS-002`, `DevanagariFallback`, Console Errors):** Fixed `Weather_RainVFX` & `Weather_SnowVFX` null materials across 4 maps (`BrokenMats=0`), fixed `DevanagariFallback SDF.asset` null `m_AtlasTextures`, fixed concave `Quad` collider errors (`DestroyImmediate`), and fixed `RiverWaterFlowAnimator` `_FlowSpeed` Vector/Float mismatch (`0` console errors, `0` warnings in live PlayMode).
- **Resolved (`203cf52` â€” Complete Upgrade Pass):** Wired all 7 touch controls + `inputProvider` on `HaldwaniNainital` & `HillDrive` + `qualityButton` on all 5 maps (`inpMissing=[]`, `hudMissing=[]`); clamped all 13 `CarSpecSO` RHD FPV heights strictly below cabin roof (`9/9` tests passing); expanded `CarCustomizationApplier` coverage for `Fender`/`Grille`/`Tire`/`Headlights`/`Glass`/`Paint`; added interactive `UNLOCK (N COINS)` & 4-stat `GARAGE UPGRADES` (`Engine/Brakes/Suspension/Tyres` Lv 0â€“3) with `UI_Click`/`UI_Unlock` SFX; built `MountainMiniMapUI` (route/bay/traffic radar), `ReverseAssistUI` (rear proximity bar), and Checkpoint PB split deltas; synthesized & assigned 4 distinct engine classes across all 13 `AudioConfig_*.asset` files; added `18` LODGroups on `DevprayagRoute` + static prop batching.
- **Resolved (`Point 01`, `UI-001`, `CAM-001`, `TECH-002`, `TECH-003`):** Redesigned Home Menu vertical layout & full-screen 5-map Route/Settings pages, synced `PositionHornOppositeSteering()`, calibrated RHD `fpvCameraLocalOffset` on all 13 `CarSpecSO`s, expanded automated tests to `9/9 Passed`, and guarded URP asset dirtying in Editor.

---

## 2. Remaining Open Issues & Untested Areas

### P1 â€” High Priority (Next Engineering Sprint)
1. **High-Poly Vehicle Decimation & Mesh Batching (`PERF-001`):** Decimate/batch `FortunerCar` (`1.24M` tris), `JimnyCar` (`3,290` MRs), `G63Car` (`764` MRs), `AltoCar` (`696k`), `GypsyCar` (`637k`), `SafariCar` (`502k`), `HiluxCar` (`428k`), and `ScorpioNCar` (`394k`) to `< 80k` tris & `< 25` MRs per car for Android GPU/RAM stability.
2. **Scene `LODGroup` & Static Batching (`PERF-002`):** Add LOD culling/batching to roadside props across `UttarakhandRoute` (`5,751` MRs), `HillDrive` (`4,826` MRs), `HaldwaniNainital` (`3,441` MRs), and `DevprayagRoute` (`1,120` MRs).
3. **Full Start-to-Finish Live Driving Traversal (`NOT TESTED`):** Complete uninterrupted manual drive-throughs on all 5 maps verifying road collider seams, hairpins, passing-bay traffic encounters, fuel balance, checkpoints, and summit triggers.
4. **Fresh Post-Stabilization APK & Physical Android Device QA (`NOT TESTED`):** Build a new APK from commit `17ff670+` and test on real Android ARM64 hardware (multitouch controls, audio latency, 15-min thermal/FPS pacing, 16:9 / 20:9 / tablet aspect ratios).

### P2 â€” Medium Priority (Polish & Tech Debt)
5. **Distinct Engine Audio Clips (`AUD-003`):** Replace shared `Engine_Loop_Placeholder` across the 13 `AudioConfig_*.asset` files with class-distinct petrol/diesel/V8 engine recordings.
6. **Visual FPV & Customization Inspection Across All 13 Vehicles (`CAM-001`):** Visually inspect cabin/dashboard/windscreen framing and all 9 customization categories across all 13 vehicles in PlayMode.
7. **Interactive Vehicle Purchase Flow (`PROG-001`):** Add an explicit "UNLOCK FOR N COINS" click button in `MainMenuController` when viewing locked vehicles (currently shows `LOCKED (N COINS)` badge; backend `TryPurchaseVehicle()` is ready).
8. **Code & Asset Cleanup (`VEH-002`, `VEH-003`, `TECH-001`):** Remove 6 duplicate `Assets/_Project/Data/CarSpecs/` assets after verifying references, retire dead legacy drivetrain block in `CarController.cs`, and archive unused prototype models (`Creta`, `SwiftDzire`, `Innova`) outside `Assets/`.

---

# 10 â€” Assets, Placeholders & Test/Debug Guide

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) â€” `A2` (`Creta`, `Innova`, `SwiftDzire` archived to `RawModels_Archive/`), `A3` (6 legacy `CarSpecSO`s removed).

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
- **Run Automated Tests:** Unity Test Runner â†’ `EditMode` & `PlayMode` â†’ `HillDrive.Tests.HillDriveCoreTests` (`6/6 Passed`).
- **Scene/Asset Maintenance Tool:** `HillDrive/Run Autopilot Scene & Asset Fixes` (`AutopilotSceneAndAssetFixer.cs`).
- **APK Builder Menu:** `HillDrive/Build Final Test APK` (`BatchApkBuilder.cs` â†’ `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk`).
- **In-Game Debug Overlay:** `#if UNITY_EDITOR || DEVELOPMENT_BUILD` `DebugPanel` (`DEBUG` button top-left) â€” `GameplayTestMode.CleanRoad` is now **OFF by default** (`HD_CleanRoad_Master_v2`) and can be toggled ON manually for road-only QA.

