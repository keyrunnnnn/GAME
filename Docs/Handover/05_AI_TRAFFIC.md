# 05 — Unified AI Traffic & Roadside Obstacles

**Last Updated:** 2026-12-08 (`feature/full-autopilot-stabilization`, commit `17ff670`)

**Status Summary:**
- **Unified Kinematic Traffic Architecture (`EncounterDirector` + `KinematicTrafficAgent` + `RoadData` + `PassingBayRegistry` + `MapTrafficConfigSO`):** **`WORKING` across all 5 gameplay maps!**
- **Legacy Traffic (`SingleLaneTrafficManager`):** **`DEACTIVATED / RETIRED`** in `UttarakhandRoute` and `DevprayagRoute` (`ActiveLegacyTraffic = 0` across all 5 maps).
- **Oncoming Traffic ON/OFF Toggle:** **`WORKING` & Live PlayMode Verified** (Main Menu Settings + In-Game Settings Drawer; live despawn confirmed `4 -> 0` oncoming agents on toggle OFF).
- **Roadside Livestock (`RoadsideLivestock`):** **`WORKING`** — Reacts to approach and `CarEffectsController.OnPlayerHornHonked`.

---

## 1. Unified Traffic Architecture (All 5 Maps)

| Component | Script / Asset | Role | Current Status |
| :--- | :--- | :--- | :--- |
| **`EncounterDirector`** | `Assets/_Project/Scripts/Gameplay/Traffic/EncounterDirector.cs` | Master pool/streaming manager (`maxActiveVehicles`, `min/maxSpawnAhead`, `despawnDistance`). Auto-loads `MapTrafficConfigSO` fallback by scene name if null, uses `"Player"`-tag lookup, strips stray player controllers (`CarController`, `SurfaceDetector`, `WheelCollider`, etc.) & `playOnAwake` from traffic prefabs. | **ACTIVE on 5/5 maps** (`12–19` traffic prefabs wired). Live PlayMode verified on `UttarakhandRoute` (`4` agents) & `JoshimathBugyalRoute` (`4–5` agents). |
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
  1. `MainMenu` → Settings → `ONCOMING TRAFFIC: ON / OFF` (`MainMenuController.EnsureOncomingTrafficToggleButton()`).
  2. In-Game Pause/Settings Drawer → `TRAFFIC: ONCOMING ON / OFF` (`DriveHudController.EnsureInGameOncomingTrafficToggle()`).

---

## 3. Critical Traffic Fixes Applied (Dec 8, 2026)
1. **`GameplayTestMode` CleanRoad Bug:** Previously defaulted to `CleanRoad = true`, silently disabling `EncounterDirector` (`ed.enabled = false`), all roadblocks, and all hazards in Editor & Dev builds. Switched to opt-in default (`false`, `HD_CleanRoad_Master_v2`).
2. **4/5 Maps Missing Traffic Config & Prefabs:** Wired `TrafficConfig_*.asset` + `19` `Traffic_*.prefab` references onto `EncounterDirector` in `JoshimathBugyalRoute`, `DevprayagRoute`, `HaldwaniNainital`, and `HillDrive`.
3. **`Traffic_Alto.prefab` Stray Player Controller:** Stripped player `CarController`, `SurfaceDetector`, `CarEffectsController`, `FuelSystem`, and `WheelCollider` from `Traffic_Alto.prefab` (which previously caused `FindAnyObjectByType<CarController>()` to grab a traffic car on `JoshimathBugyalRoute`) and added defensive stripping in `EncounterDirector.ConvertToKinematicAgent()`.
4. **Traffic `playOnAwake` Horn Blasts:** Disabled `playOnAwake` across all 19 `Traffic_*.prefab` assets and scene-baked `TrafficPool_Root/*/HornAudio` objects.

## 4. Remaining Untested Items
- Live head-on narrow-road passing-bay encounters, hill-side yield deadlocks, and long-session streaming across all 5 maps remain **`NOT TESTED`** via full manual driving.
