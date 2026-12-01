# 04. World & Maps

## 1. Map Comparison
| Map Scene | Route Length | Terrain / Height | Generation Method | Status |
| :--- | :---: | :--- | :--- | :--- |
| **`UttarakhandRoute.unity`** (Focus) | **7.40 km (`7,404 m`)** | Procedural Himalayan 3-ridge terrain (`38 m` start to `440 m` summit) | `UttarakhandRouteGenerator.cs` (`HillDrive/9. Build Uttarakhand Route Map`) | **WORKING** (main map, enhanced visuals + Indian signs) |
| **`DevprayagRoute.unity`** (New) | **2.23 km (`2,233 m`)** | Sculpted `35–55°` river-gorge valley terrain (`16 m` river to `158 m` pass) | `DevprayagRouteGenerator.cs` (`HillDrive/Environment/Build Devprayag Reference Map`) | **WORKING** (reference-matched map, in `EditorBuildSettings`) |
| **`HaldwaniNainital.unity`** | `~2.6 km` | Steep mountain gorge terrain (`HaldwaniNainitalTerrain`) + `NainiLake_Water` | `HaldwaniNainitalGenerator.cs` | **WORKING** (repaired spawn/cam; older HUD) |
| **`HillDrive.unity`** | `~4.6 km` | Original foothills terrain (`HimalayanTerrain`) | `HimalayanTerrainGenerator.cs` + `MountainRoadGenerator.cs` | **WORKING** (repaired spawn/cam; older HUD) |

## 2. `UttarakhandRoute.unity` Details
- **Road Generation:** `RoadSpline` (`UnityEngine.Splines.SplineContainer`) with 83+ knots across 3 ridges, 2 valleys, and 2 straightaways, grade-clamped via `ClampSplineGradeTangents(..., 0.142f)`.
- **Road Width & Materials:** Variable width (`BaseSingleLaneWidth = 3.5 m`, `HairpinWidth = 5.2 m`, `PassingBayWidth = 5.5 m`), 3 submeshes (`Mat_WornAsphalt`, `Mat_PatchedAsphalt`, `Mat_GravelPothole`).
- **Road Edges (Brief #2 Phase 6):**
  - **~65% Sloped Shoulder:** `0.85 m` `MountainRoad_SoftShoulders` (`PhysicMaterial_SoftShoulder`) + gentle `0.65 m` skirt.
  - **~35% Sheer Vertical Cut:** `t in [0.14..0.25], [0.45..0.57], [0.76..0.88]` — zero shoulder on valley side, `-18 m` vertical cliff drop, and visually obvious orange-amber `MountainRoad_SheerCurbs` (`4,156` verts).
- **Barriers & Parapets:** ~35% patchy steel crash barriers + ~18% stone parapets.
- **Hazards & Roadside Life:**
  - `RiverCrossingBuilder.cs`: Valley 2 flowing river crossing (`WaterCrossingVolume`, `RiverWaterFlowAnimator`, boulders) + Valley 1 riverbed wash + 3 broken road patches (`RoadHazardZone`).
  - `RoadblocksBuilder.cs`: Visible landslide debris/boulders with bypass lanes.
  - `RoadsideLifeBuilder.cs`: Villages/houses, terraced fields, prayer flags, pine/deodar trees, and `RoadsideLivestock` (goats/cows).
- **Sky, Lighting & Post-Processing:** Real-time `Directional Light` + `WeatherAndAtmosphereController` skybox/fog presets + `QualityPresetController` (Mobile Balanced 60 FPS) + `HillDriveVolumeProfile.asset` (ACES Tonemapping + Color Adjustments) + valley `ExponentialSquared` fog.
- **Visual Enhancements (`UttarakhandVisualEnhancer.cs`):**
  - Generated `512px ASTC_6x6` textures: `Himalayan_CliffRock.png`, `Himalayan_CutSoil.png`, `BRO_MountainAsphalt.png`, `Himalayan_RiverRapids.png`, `BRO_ParapetYellowBlack.png`, `IndianRoadSigns.png`, and `WildCliffPlant.png`.
  - Custom lightweight URP water shader `Assets/_Project/Shaders/HimalayanRiverWater.shader` applied to `Mat_NainiLakeWater` and `Mat_AnimatedRiverStream`.
  - `3,624` GPU-instanced Terrain trees/plants/rocks (`DeodarPine_Terrain`, `BuranshTree_Terrain`, `WildCliffPlant_Card`, `CliffRockOutcrop_Terrain`).
  - Old `Uttarakhand_Landmarks` / `RoadArchway` boards removed and replaced with `22` real Indian IRC road signs (`Speed Limit 30/40`, `Curve Ahead`, `Narrow Road`).

## 3. Editor World Generation Tools
- `HillDrive/9. Build Uttarakhand Route Map` (`UttarakhandRouteGenerator.cs`) — rebuilds spline, terrain, road/shoulder/sheer-curb meshes, river crossing, roadblocks, roadside life, and HUD.
- `HillDrive/Environment/Enhance Uttarakhand Visuals` (`UttarakhandVisualEnhancer.cs`) — applies generated PBR textures, river shader, GPU-instanced trees/plants/outcrops, Indian IRC signs, and ACES/fog look-dev.
- `HillDrive/Environment/Build Devprayag Reference Map` (`DevprayagRouteGenerator.cs`) — builds the `2.23 km` `DevprayagRoute.unity` map with sculpted valley slopes, steel truss bridge, hairpin convex mirror, and `2,586` GPU-instanced trees/plants.
- `HillDrive/Optimize Menu Assets & Scene` (`MenuOptimizationUtility.cs`) — optimizes vehicle textures/models and `MainMenu.unity`.
- `HillDrive/Catalog/Build 15-Car Showcase and Gameplay Prefabs` (`VehicleCatalogBuilder.cs`) — regenerates all 15 `Resources/Vehicles/` & `Resources/Prefabs/Showcase/` prefabs.
- `HillDrive/Traffic/Build All Textured Traffic Prefabs` (`TrafficPrefabsBuilder.cs`) — regenerates all 17 `Traffic_*.prefab` assets.
