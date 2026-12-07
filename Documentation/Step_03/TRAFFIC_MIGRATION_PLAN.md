# Traffic Migration Plan — STEP 03 (Phase B)

## 1. Canonical Architecture
```mermaid
flowchart LR
    Config["MapTrafficConfigSO (Per-Map Tuning)"] --> ED["EncounterDirector (Central Spawner & Pool)"]
    RD["RoadData (Spline Arc-Length + Curvature + PassingBays)"] --> ED
    RD --> KTA["KinematicTrafficAgent (Road Following, Yielding, Obstacle Avoidance)"]
    PBR["PassingBayRegistry"] --> KTA
    ED --> KTA
```

## 2. Migration Steps
1. Create `MapTrafficConfigSO` (`Assets/_Project/Scripts/Gameplay/Traffic/MapTrafficConfigSO.cs`) for per-map density, min/max speed, spawn/despawn distances, following distance, oncoming %, and max active traffic.
2. Add `ApplyConfig(MapTrafficConfigSO)` support to `EncounterDirector` (preserving existing serialized defaults when no config is assigned).
3. **UttarakhandRoute:** Verify `EncounterDirector` + `RoadData` (`57` bays) and ensure no duplicate legacy manager is active.
4. **JoshimathBugyalRoute:** Verify `EncounterDirector` + `RoadData` (`27` bays) and attach `MapTrafficConfigSO`.
5. **DevprayagRoute:** Disable legacy `SingleLaneTrafficManager`, add `RoadData` + `PassingBayRegistry` + `EncounterDirector` wired to its `2,233 m` `SplineContainer`.
6. **HaldwaniNainital & HillDrive:** Add `RoadData` + `PassingBayRegistry` + `EncounterDirector` wired to their verified `2,554 m` and `4,635 m` `SplineContainer`s with conservative mountain traffic density.
