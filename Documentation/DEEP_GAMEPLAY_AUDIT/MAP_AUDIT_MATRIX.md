# HILL DRIVE UTTARAKHAND — MAP AUDIT MATRIX

**Audit Date:** 2026-12-08 | **Build Settings:** All 6 scenes `[ON]` in `EditorBuildSettings`

| Metric / System | MainMenu | UttarakhandRoute | JoshimathBugyalRoute | DevprayagRoute | HaldwaniNainital | HillDrive |
|---|---|---|---|---|---|---|
| **Scene File** | `MainMenu.unity` | `UttarakhandRoute.unity` | `JoshimathBugyalRoute.unity` | `DevprayagRoute.unity` | `HaldwaniNainital.unity` | `HillDrive.unity` |
| **Scene Size (Disk)** | N/A (<12 MB) | `25.54 MB` | N/A (<12 MB) | N/A (<12 MB) | `12.99 MB` | `17.91 MB` |
| **Total GameObjects** | `185` | `7,202` | `763` | `1,558` | `4,796` | `6,446` |
| **MeshRenderers** | `46` | **`5,751`** (HIGH RISK) | `590` | `1,120` | **`3,441`** (HIGH RISK) | **`4,826`** (HIGH RISK) |
| **LODGroups** | `6` | **`0`** (FAIL) | `1` | **`0`** (FAIL) | **`0`** (FAIL) | **`0`** (FAIL) |
| **Realtime Lights** | `2` | **`7`** (HIGH) | `3` | `3` | `3` | `3` |
| **Missing Scripts** | `0` (PASS) | `0` (PASS) | `0` (PASS) | `0` (PASS) | `0` (PASS) | `0` (PASS) |
| **Broken / Null Materials** | `0` (PASS) | **`2`** (Rain/Snow VFX) | `0` (PASS) | **`2`** (Rain/Snow VFX) | **`2`** (Rain/Snow VFX) | **`2`** (Rain/Snow VFX) |
| **AudioListeners** | `1` (PASS) | `1` (PASS) | `1` (PASS) | `1` (PASS) | `1` (PASS) | `1` (PASS) |
| **PlayOnAwake AudioSources** | `0` (PASS) | **`6`** (2 Horns, 3 Eng, 1 Null) | `1` (Engine) | **`4`** (2 Horns, 1 Eng, 1 Null) | `2` (1 Eng, 1 Null) | `2` (1 Eng, 1 Null) |
| **Terrain Size** | None | `2400 x 650 x 2400` | `2000 x 520 x 2000` | `1800 x 380 x 1800` | `2400 x 620 x 2400` | `2000 x 600 x 2000` |
| **PlayerVehicleSpawner** | N/A | Present | Present | Present | Present | Present |
| **CarInputProvider** | N/A | Present | **`MISSING (P0)`** | Present | Present | Present |
| **DriveHudController** | N/A | Present | Present | Present | Present | Present |
| **CameraManager** | N/A | Present | Present | Present | Present | Present |
| **RouteProgressManager** | N/A | Present | Present | Present | Present | Present |
| **QualityPresetController** | N/A | Present | Present | Present | Present | Present |
| **HimalayanAmbienceController** | N/A | Present | Present | Present | Present | Present |
| **EncounterDirector** | N/A | Present (`TrafficConfig_Uttarakhand`) | Present (**`NULL_CONFIG`**) | Present (**`NULL_CONFIG`**) | Present (**`NULL_CONFIG`**) | Present (**`NULL_CONFIG`**) |
| **RoadData / PassingBayRegistry** | N/A | Present / Present | Present / Present | Present / Present | Present / Present | Present / Present |
| **Legacy SingleLaneTrafficMgr** | N/A | **`1` (DUPLICATE)** | `0` | **`1` (DUPLICATE)** | `0` | `0` |
| **FuelPickups / Hazards / Water** | 0 / 0 / 0 | `3 / 3 / 1` | `3 / 0 / 1` | `2 / 0 / 0` | `3 / 3 / 0` | `3 / 3 / 0` |
| **Start-to-Finish Drive Verified** | N/A | **`NOT TESTED`** (Spawn only) | **`FAIL / BLOCKED`** (No Input) | **`NOT TESTED`** | **`NOT TESTED`** | **`NOT TESTED`** |

## Key Map-Level Conclusions
1. **Zero gameplay maps have been verified playable start-to-finish** via continuous live driving. Static component presence does NOT guarantee continuous road colliders, gap-free terrain transitions, reachable checkpoints, or summit trigger activation.
2. **`JoshimathBugyalRoute` has a confirmed P0 blocker (`MAP-001`):** `CarInputProvider` is completely absent, making the map undrivable.
3. **`UttarakhandRoute` and `DevprayagRoute` suffer from duplicate traffic systems (`TRA-002`)** AND baked `HornAudio (playOnAwake=true)` objects (`AUD-002`) that trigger unwanted horn audio on load/pool activation.
4. **4 of 5 maps have `EncounterDirector.mapTrafficConfig = NULL` (`TRA-001`)**, `0` LODGroups (`PERF-002`), and `NULL` Rain/Snow VFX materials (`VIS-002`).
