# HILL DRIVE UTTARAKHAND — VEHICLE AUDIT MATRIX

**Playable Prefabs in `Assets/Resources/Vehicles/`:** `13`
**Unavailable Catalog Entries (Preserved as `IsAvailable = false`):** `2` (`DefenderCar`, `IsuzuCar`)

| Vehicle Prefab | Triangles | MeshRenderers | LODGroups | RB Mass (kg) | Prefab `CarSpecSO` | WheelVisualBinder Prefab State | `CarLightsController` Serialized Refs | Audio Prefab (`PoA`) | AudioConfig Clip (`idle` / `shift`) | Critical / High Issues |
|---|---|---|---|---|---|---|---|---|---|---|
| **AltoCar** | **`696,774`** | **`216`** | 1 | 780 | `NO_SPEC` (runtime load) | `bound=False` (runtime: `1,1,1,1`) | `head=6, brake=4, rev=2` (**ALL NULL**) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | `PERF-001`, `VIS-001`, `AUD-001`, `AUD-003` |
| **BoleroCar** | `35,218` | `39` | 1 | 1880 | `NO_SPEC` (runtime load) | `bound=False` (runtime: `2,2,2,4`) | `head=6, brake=4, rev=2` (**ALL NULL**) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | `VIS-001`, `VIS-003`, `AUD-001`, `AUD-003` |
| **DusterCar** | `38,440` | `37` | 1 | 1480 | `NO_SPEC` (runtime load) | `bound=False` (runtime: `2,1,1,1`) | `head=6, brake=4, rev=2` (**ALL NULL**) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | `VIS-001`, `VIS-003`, `AUD-001`, `AUD-003` |
| **FortunerCar** | **`1,239,901`** | **`329`** | 1 | 2180 | `NO_SPEC` (runtime load) | **`Fused/incomplete (0,0,2,2)`** | `head=6, brake=4, rev=2` (**ALL NULL**) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | **`VEH-001 (P0)`**, `PERF-001`, `VIS-001`, `AUD-001` |
| **G63Car** | **`377,566`** | **`764`** | 1 | 2350 | `NO_SPEC` (runtime load) | `bound=False` (runtime: `1,2,1,1`) | `head=6, brake=4, rev=2` (**ALL NULL**) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | `PERF-001`, `VIS-001`, `AUD-001`, `AUD-003` |
| **GypsyCar** | **`637,894`** | `102` | 1 | 1020 | `NO_SPEC` (runtime load) | Runtime verified: `bound=True` (`7,7,9,8`) | Runtime verified: **`0 non-null`** | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | `PERF-001`, **`VIS-001` (PlayMode)**, **`AUD-001` (PlayMode)** |
| **HiluxCar** | **`428,678`** | `70` | 1 | 2220 | `NO_SPEC` (runtime load) | `bound=False` (runtime: `1,1,1,1`) | `head=6, brake=4, rev=2` (**ALL NULL**) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | `PERF-001`, `VIS-001`, `VIS-003`, `AUD-001` |
| **JimnyCar** | **`602,006`** | **`3,290`** | 1 | 1090 | **`CarSpec_Thar` (WRONG)** | `bound=False` (`465,440,437,448` MRs!) | `head=6, brake=4, rev=2` (**ALL NULL**) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | **`PERF-001 (3,290 MRs!)`**, `VEH-002`, `VIS-001`, `AUD-001` |
| **RaptorCar** | `170,466` | `39` | 1 | 2450 | `NO_SPEC` (runtime load) | `bound=False` (runtime: `1,1,1,1`) | `head=6, brake=4, rev=2` (**ALL NULL**) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | `PERF-001`, `VIS-001`, `VIS-003`, `AUD-001` |
| **SafariCar** | **`502,128`** | `74` | 1 | 1825 | `NO_SPEC` (runtime load) | `bound=False` (runtime: `1,1,1,1`) | `head=6, brake=4, rev=2` (**ALL NULL**) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | `PERF-001`, `VIS-001`, `AUD-001` |
| **ScorpioNCar** | **`394,466`** | `89` | 1 | 1880 | `NO_SPEC` (runtime load) | `bound=False` (runtime: `1,1,1,1`) | `head=6, brake=4, rev=2` (**ALL NULL**) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | `PERF-001`, `VIS-001`, `VIS-003`, `AUD-001` |
| **TharCar** | `252,302` | `101` | 1 | 1750 | `NO_SPEC` (runtime load) | Native `WheelVisual_FL/FR/RL/RR` | `head=6, brake=4, rev=2` (non-null, disabled in prefab) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | `PERF-001`, `AUD-001`, `AUD-003` |
| **WranglerCar** | `49,564` | `51` | 1 | 1820 | `NO_SPEC` (runtime load) | `bound=False` (runtime: `2,2,2,2`) | `head=6, brake=4, rev=2` (**ALL NULL**) | Legacy (`PoA=1`) | `Engine_Loop_Placeholder` / `Impact_Thud` | `VIS-001`, `VIS-003`, `AUD-001` |

## Key Vehicle-Level Conclusions
1. **Polycount & Draw-Call Crisis:** Only 3 vehicles (`BoleroCar` 35k, `DusterCar` 38k, `WranglerCar` 49k) meet mobile triangle budgets (`< 80k`). **`FortunerCar` (1.24M tris)** and **`JimnyCar` (3,290 MeshRenderers)** are severe Android performance/memory hazards.
2. **Lights Broken on 12/13 Vehicles (`VIS-001`):** Cloned TharCar arrays contain all `null` references, bypassing `AutoDiscoverRenderersIfEmpty()`, and SpotLight beams sit at Thar's `(-0.56, 1.05, 1.75)` on every car (`VIS-003`).
3. **Audio Duplication & Lack of Uniqueness (`AUD-001`, `AUD-003`):** All 13 vehicles play TWO simultaneous copies of `Engine_Loop_Placeholder` at runtime (`CarEffectsController` + `VehicleAudioController`) and lack distinct engine recordings per vehicle class.
4. **FPV Calibration (`CAM-001`):** None of the 13 vehicles have visually verified interior driver-eye coordinates; all rely on a single centered bounding-box formula (`x = 0.00`).
5. **Handling Differentiation:** `PlayerVehicleSpawner` loads `Resources/CarSpecs/CarSpec_*.asset` at runtime via `VehicleCatalog.LoadCarSpec()`, so mass/torque/speed specs do differentiate vehicles when spawned normally — however `CarSpecSO.reverseGearRatio` and `finalDriveRatio` are unused (`VEH-003`), and live driving feel across all 13 vehicles has `NOT TESTED` status.
