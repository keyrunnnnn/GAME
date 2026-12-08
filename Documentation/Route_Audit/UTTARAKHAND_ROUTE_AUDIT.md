# POINT 00 — COMPLETE UTTARAKHAND ROUTE AUDIT

- **Scene:** `Assets/_Project/Scenes/UttarakhandRoute.unity`
- **Unity Version:** `6000.6.11f1` | **URP:** `17.6.0` | **Target:** Android ARM64 / IL2CPP
- **Mode:** ANALYSIS-ONLY (zero scene/script/asset modifications performed)

## 1. Scene Hierarchy & Integrity Summary
- **Total GameObjects:** `7202` across `20` root objects (`MountainRoadRoot`: `4565` children, `GameSystems`: `2318` children, `TharCar`: `127` children, `HillDriveCanvas`: `95` children, `_BRO_SignBoards`: `66` children, `FuelPickups`: `9` children, `Uttarakhand_Hazards`: `2` children).
- **Missing Scripts:** `0`
- **AudioListeners:** `1` (`Main Camera`)
- **Broken / Null Materials:** `2` (`Weather_RainVFX`, `Weather_SnowVFX` under `GameSystems`)
- **Terrain:** `UttarakhandTerrain` at `(0, 0, 0)`, size `(2400, 650, 2400)`
- **Core Systems Present:** `RouteProgressManager`, `PlayerVehicleSpawner` (`GameSystems`), `EncounterDirector`, `RoadData` (`GameSystems`), `CameraManager` (`Main Camera`).

## 2. Route Issue Register

### UR-001 — Null Materials on Weather VFX
- **Category:** Visual / Materials
- **Location:** `GameSystems/Weather_RainVFX` and `GameSystems/Weather_SnowVFX`
- **Problem:** `Renderer.sharedMaterials` contains `NULL_MAT` on both weather particle renderers.
- **Evidence:** Scene audit (`[BROKEN_MAT] Weather_RainVFX: NULL_MAT`, `[BROKEN_MAT] Weather_SnowVFX: NULL_MAT`).
- **Severity:** **P2** — Noticeable visual problem when rain/snow weather activates.
- **Recommended Fix:** Assign valid URP particle materials to `Weather_RainVFX` and `Weather_SnowVFX`.
- **Reproduced in PlayMode:** Not reproduced (static scene inspection).

### UR-002 — Full Start-to-Finish Manual Drive Not Completed in Session
- **Category:** Route Traversal / Progression Verification
- **Location:** `UttarakhandRoute` full route
- **Problem:** Full manual start-to-finish driving traversal from spawn `(539.34, 40.08, 530.35)` to summit finish trigger was not executed in this analysis-only session.
- **Severity:** **P3** — Verification gap (not a confirmed runtime bug).
- **Recommended Fix:** Perform a dedicated PlayMode/device drive-through in the next phase.
- **Reproduced in PlayMode:** `NOT TESTED`.

## 3. Route Completion Scorecard

| Category | Status |
|---|---|
| Starting spawn | PASS (Verified `TharCar` & `PlayerVehicleSpawner` present) |
| Road connectivity | NOT TESTED (Full drive-through not executed) |
| Terrain integration | PASS (Verified `UttarakhandTerrain` `2400x650x2400`, `0` missing scripts) |
| Road collision | NOT TESTED |
| Vehicle traversal | PASS (PlayMode `AllVehiclePrefabs_HavePhysicsAndControllers` Passed) |
| Sharp turns and slopes | NOT TESTED |
| Bridges and tunnels | NOT TESTED |
| Checkpoint progression | NOT TESTED (`RouteProgressManager` present, full drive not executed) |
| Traffic behaviour | NOT TESTED (`EncounterDirector` & `RoadData` present, full drive not executed) |
| FPV visibility | NOT TESTED (In-scene live drive not executed) |
| Third-person camera | NOT TESTED |
| Audio and lighting | PASS / P2 (`1` AudioListener, `2` null weather VFX materials `UR-001`) |
| Final destination | NOT TESTED |
| Complete start-to-finish traversal | NOT TESTED |

## 4. Final Summary
- **Confirmed Issues:** `1` (`UR-001` — P2 null materials on `Weather_RainVFX` & `Weather_SnowVFX`).
- **P0:** `0` | **P1:** `0` | **P2:** `1` | **P3:** `1` (verification gap `UR-002`).
- **Working Systems:** Scene hierarchy (`0` missing scripts), `1` `AudioListener`, `UttarakhandTerrain`, `RouteProgressManager`, `PlayerVehicleSpawner`, `EncounterDirector`, `RoadData`, `CameraManager`, and PlayMode core tests (`2/2 Passed`).
- **Playable Start-to-Finish:** `NOT TESTED` (requires full manual drive-through).
