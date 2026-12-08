# PERF-001 Vehicle Decimation & Draw-Call Optimization Report

**Branch:** `perf/perf-001-vehicle-decimation`  
**Tag:** `perf-001-done`  
**Unity:** `6000.6.11f1` | **Pipeline:** URP `17.6.0` | **Target:** Android ARM64 / IL2CPP  

## Executive Summary

All 10 high-poly / high-draw-call playable vehicles (`AltoCar`, `FortunerCar`, `G63Car`, `GypsyCar`, `HiluxCar`, `JimnyCar`, `RaptorCar`, `SafariCar`, `ScorpioNCar`, `TharCar`) have been reduced well within Android mobile budgets (`≤ 80,000` LOD0 triangles and `≤ 25` LOD0 MeshRenderers) while preserving all 14 working systems:

- **Wheel Binding:** `13/13` playable vehicles report `bound=True` (`1` MR per wheel = `4` wheel MRs).
- **Lights (`CarLightsController`):** Headlight, brake light, and reverse light lenses are preserved as separate named children (`Headlight_Lenses`, `BrakeLight_Lenses`, `ReverseLight_Lenses`) and rewired cleanly.
- **Customization (`CarCustomizationApplier`):** All unique material slots are preserved as multi-submesh indices on `Body_LOD0/1/2` and `Wheel_FL/FR/RL/RR`.
- **LODGroup & Compression:** 3-level `LODGroup` (`100%–35%` LOD0, `35%–15%` LOD1, `15%–3%` LOD2) configured on all 10 optimized vehicles; `ModelImporterMeshCompression.Off` on LOD0/wheels/lights and `Medium` on LOD1/LOD2.
- **Untouched Assets:** `BoleroCar`, `DusterCar`, `WranglerCar`, `DefenderCar`, `IsuzuCar`, all `.unity` scenes, all `CarSpecSO` assets, and all runtime `Assets/_Project/Scripts/Vehicle/*.cs` scripts have **zero** modifications.
- **Tests:** `11/11` EditMode and `11/11` PlayMode tests pass, including two new regression tests (`AllPlayableVehicles_AreWithinAndroidBudget`, `AllPlayableVehicles_BindFourWheels`).

## Before / After Metrics (LOD0)

| Vehicle | Before Tris | After LOD0 Tris | Before MRs | After LOD0 MRs | Materials | Wheel Binding |
|---|---:|---:|---:|---:|---:|---|
| `AltoCar` | 696,774 | 64,324 | 216 | 8 | 40 | `bound=True` (4 pivots) |
| `FortunerCar` | 1,239,901 | 59,369 | 329 | 6 | 16 | `bound=True` (4 pivots) |
| `G63Car` | 188,873 | 51,540 | 53 | 5 | 32 | `bound=True` (4 pivots) |
| `GypsyCar` | 637,894 | 64,324 | 102 | 8 | 26 | `bound=True` (4 pivots) |
| `HiluxCar` | 428,678 | 63,661 | 70 | 7 | 64 | `bound=True` (4 pivots) |
| `JimnyCar` | 284,232 | 55,207 | 142 | 5 | 64 | `bound=True` (4 pivots) |
| `RaptorCar` | 170,466 | 61,448 | 39 | 5 | 12 | `bound=True` (4 pivots) |
| `SafariCar` | 502,128 | 63,874 | 74 | 7 | 33 | `bound=True` (4 pivots) |
| `ScorpioNCar` | 394,466 | 64,005 | 89 | 8 | 46 | `bound=True` (4 pivots) |
| `TharCar` | 141,424 | 64,250 | 43 | 8 | 7 | `bound=True` (Native) |
| `BoleroCar` *(untouched)* | 35,218 | 35,218 | 39 | 39 | 4 | `bound=True` |
| `DusterCar` *(untouched)* | 38,440 | 38,440 | 37 | 37 | 18 | `bound=True` |
| `WranglerCar` *(untouched)* | 49,564 | 364 (LOD0) | 51 | 19 (LOD0) | 16 | `bound=True` |

## Artifacts & Verification

- **Baseline & After JSON:** `Builds/PerfBaseline.json`, `Builds/PerfAfter.json`
- **FPV Screenshots:** `Builds/PerfScreenshots/<Car>.png` (10 optimized vehicles)
- **Automated Tests:** `Assets/_Project/Tests/EditMode/HillDriveCoreTests.cs` (`11/11` EditMode, `11/11` PlayMode)
- **Android Device Testing:** Not performed in this session (no Android device connected); recommended before final release build.
