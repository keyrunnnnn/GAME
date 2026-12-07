# Map & Environment Audit

| Map | Size | Traffic | RoadData | Jerrycans | LODGroups | Visual & Structural Notes |
|---|---:|---|:---:|:---:|:---:|---|
| `UttarakhandRoute.unity` | `25.54 MB` | `EncounterDirector` + Legacy | Yes | 3 | `0` | Flagship 7.35+ km route. Triplanar terrain + ACES Post-FX + 3D Deodar pines + IRC signs. **Bottleneck:** `5,652` MeshRenderers with `0` LODGroups; legacy `SingleLaneTrafficManager` still present alongside `EncounterDirector`. |
| `JoshimathBugyalRoute.unity` | `1.39 MB` | `EncounterDirector` | Yes | 3 | `0` | New 3.65 km 6-biome route (Forest Checkpost, Kausani Tea Gardens, Hairpin Mirror, River Ford `WaterCrossingVolume`, Snowy Gorge, Bugyal Meadow). `3,431` road-cleared trees. |
| `DevprayagRoute.unity` | `1.88 MB` | Legacy `OncomingTrafficCar` | **No** | 2 | `0` | Sculpted valley with Triplanar terrain & turquoise river. **Gap:** No `RoadData` / `EncounterDirector` passing-bay traffic yet. |
| `HaldwaniNainital.unity` | `12.97 MB` | **None** | **No** | Yes | `0` | Upgraded to modern `HillDriveCanvas.prefab` & `CHASE/FPV` cameras. **Gap:** Zero AI traffic. |
| `HillDrive.unity` | `17.88 MB` | **None** | **No** | Yes | `0` | Classic warmup climb upgraded to modern `HillDriveCanvas.prefab` & `CHASE/FPV` cameras. **Gap:** Zero AI traffic. |
| `MainMenu.unity` | `0.35 MB` | N/A | N/A | N/A | `0` | 3D Himalayan showroom diorama (stone plinth, peaks, Deodar pines), `InteractiveTurntable`, 5-button menu, `CustomizePanel`. |
