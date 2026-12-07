# Traffic Architecture Audit — STEP 03 (Phase A)

**Branch:** `feature/step-03-traffic-unification` · **Unity:** `6000.6.11f1`

## 1. Live Scene-by-Scene Traffic Findings

| Map | Spline Length | RoadData | Passing Bays | EncounterDirector | Legacy SingleLaneTrafficManager | OncomingTrafficCar |
|---|---:|:---:|---:|:---:|:---:|:---:|
| `UttarakhandRoute` | `7,408 m` | Yes | `57` | **Yes** | No | `0` |
| `JoshimathBugyalRoute` | `3,655 m` | Yes | `27` | **Yes** | No | `0` |
| `DevprayagRoute` | `2,233 m` | No | `0` | No | **Yes** | `0` |
| `HaldwaniNainital` | `2,554 m` | No | `0` | No | No | `0` |
| `HillDrive` | `4,635 m` | No | `0` | No | No | `0` |

## 2. Canonical System Selection
**`EncounterDirector` + `KinematicTrafficAgent` + `RoadData` + `PassingBayRegistry` + `IYieldDecisionPolicy`** is the most complete, road-aware, and Android-optimized system:
- Uses `RoadData` arc-length lookup (`SToT` / `TToS`) and `AutoGeneratePassingBays()` for narrow mountain roads.
- `EncounterDirector` handles centralized spawning/despawning outside immediate player proximity, object pooling, and automatic legacy `SingleLaneTrafficManager` disabling.
- `KinematicTrafficAgent` supports curvature-based speed reduction, lane-aware yielding, and obstacle/following distance checks.

## 3. Identified Gaps
- `DevprayagRoute` still runs legacy `SingleLaneTrafficManager` with no `RoadData` or `EncounterDirector`.
- `HaldwaniNainital` (`2,554 m` spline) and `HillDrive` (`4,635 m` spline) have valid `SplineContainer` geometry but zero traffic systems.
- Per-map traffic tuning (density, min/max speed, spawn/despawn distances, max active count) is not yet centralized in a `ScriptableObject` (`MapTrafficConfigSO`).
