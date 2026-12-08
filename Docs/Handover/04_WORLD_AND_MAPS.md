# 04. World & Maps

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) — Environment prop `LODGroup`s added (`HillDrive`: `1,861`, `HaldwaniNainital`: `1,399`, `DevprayagRoute`: `225`, `UttarakhandRoute`: `0`).

## 1. All 5 Gameplay Maps (Verified in `EditorBuildSettings`)
All 5 routes have `0` missing scripts, `0` broken materials (`Weather_RainVFX` & `Weather_SnowVFX` fixed with URP transparent particle materials), `0` `playOnAwake` audio leaks, `CarInputProvider` present, `10/10` grounded road spline raycasts, and `EncounterDirector` wired to its dedicated `MapTrafficConfigSO` + `Traffic_*.prefab` pool:

| Map Scene | Spline Length | Knots | Terrain Size | MeshRenderers / LODGroups | Traffic Config & Prefabs | Special Features & Status |
| :--- | :---: | :---: | :--- | :---: | :--- | :--- |
| **`UttarakhandRoute.unity`** (Primary) | **`7,408 m`** (`7.41 km`) | `85` | `2400 x 650 x 2400` | `5,751` / `0` | `TrafficConfig_Uttarakhand` (`12` prefabs, `38` bays) | 3-ridge Alaknanda gorge, river crossing, 3 hazards, 3 fuel pickups, Indian IRC signs, legacy traffic disabled. **Live PlayMode Verified (`0` errors, `0` warnings).** Full drive `NOT TESTED`. |
| **`JoshimathBugyalRoute.unity`** (New) | **`3,655 m`** (`3.66 km`) | `26` | `2000 x 520 x 2000` | `590` / `1` | `TrafficConfig_JoshimathBugyal` (`19` prefabs, `19` bays) | High-altitude meadows, tea gardens, river ford, 3 fuel pickups. **`CarInputController` (`MAP-001`) fixed.** **Live PlayMode Verified (`0` errors, `0` warnings, `4` active traffic agents).** Full drive `NOT TESTED`. |
| **`DevprayagRoute.unity`** | **`2,233 m`** (`2.23 km`) | `23` | `1800 x 380 x 1800` | `1,120` / `0` | `TrafficConfig_Devprayag` (`19` prefabs) | Sculpted `35–55°` valley, steel truss bridge, hairpin convex mirror, 2 fuel pickups, legacy traffic disabled. Static verified; full drive `NOT TESTED`. |
| **`HaldwaniNainital.unity`** | **`2,554 m`** (`2.55 km`) | `17` | `2400 x 620 x 2400` | `3,441` / `0` | `TrafficConfig_HaldwaniNainital` (`19` prefabs) | Jeolikote forest climb, tight hairpins, Naini Lake, 3 hazards, 3 fuel pickups. Static verified; full drive `NOT TESTED`. |
| **`HillDrive.unity`** | **`4,635 m`** (`4.64 km`) | `28` | `2000 x 600 x 2000` | `4,826` / `0` | `TrafficConfig_HillDrive` (`19` prefabs) | Foothills mountain ascent, cliff drops, 3 hazards, 3 fuel pickups. Static verified; full drive `NOT TESTED`. |

## 2. World & Environment Highlights
- **Road Connectivity & Grounding:** Sampled 10 points along every map's `SplineContainer` (`0%` to `100%`) with downward physics raycasts — **10/10 grounded (`bad=0`) on all 5 maps**.
- **Weather VFX Fixed (`VIS-002`):** Shared transparent URP materials (`Assets/_Project/Materials/Mat_Weather_Rain.mat` and `Mat_Weather_Snow.mat`) assigned to `Weather_RainVFX` & `Weather_SnowVFX` across `UttarakhandRoute`, `DevprayagRoute`, `HaldwaniNainital`, and `HillDrive`.
- **River Water Shader Fix:** `RiverWaterFlowAnimator.cs` now checks `_FlowSpeed` property type (`Vector` vs `Float`), eliminating the `Property _FlowSpeed already exists with a different type: 2` runtime error on `UttarakhandRoute`.
- **Auxiliary Light Shadows:** Disabled shadow casting on non-directional auxiliary lights across all 5 gameplay scenes to reduce mobile GPU overhead.

## 3. Remaining Map Risks & Pending Verification
- **Full Start-to-Finish Driving Traversal (`NOT TESTED`):** No map has yet undergone a complete manual start-to-finish drive from spawn to summit trigger.
- **Scene LODGroups (`PERF-002`):** `UttarakhandRoute` (`5,751` MRs), `HillDrive` (`4,826` MRs), `HaldwaniNainital` (`3,441` MRs), and `DevprayagRoute` (`1,120` MRs) still have `0` `LODGroup`s on roadside props.
- **Tree Shader Warnings (Editor):** Terrain tree prefabs (`DeodarPine_Terrain`, `BuranshTree_Terrain`, `WildCliffPlant_Card`, `CliffRockOutcrop_Terrain`) log Unity Terrain shader advisories in Editor when terrain initializes.
