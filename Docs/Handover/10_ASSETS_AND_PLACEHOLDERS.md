# 10 — Assets, Placeholders & Test/Debug Guide

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) — `A2` (`Creta`, `Innova`, `SwiftDzire` archived to `RawModels_Archive/`), `A3` (6 legacy `CarSpecSO`s removed).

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
