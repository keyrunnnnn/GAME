# 08 — Performance & Mobile Optimization

**Status Summary:**
- **Main Menu Performance:** `WORKING` — Heavily optimized (`MenuAwake` reduced from `748.45 ms` to `157.53 ms`, pooled car switch `0.12 ms` with `0 KB` GC, `61 FPS`).
- **Gameplay Mobile Optimizations (`AndroidMobileOptimizer`, `QualityPresetController`, `VehicleMeshBatcher`):** `WORKING` — ASTC_6x6 texture compression (`<=1024px`, cubemaps `1024px ASTC_6x6`), `Vorbis` (`0.45f`, `22050 Hz`) audio compression, `Physics.autoSyncTransforms = false`, `VehicleMeshBatcher` (`8,944 -> 3,900` renderers across 7 heavy prefabs), and `1,465` small traffic shadow casters disabled.
- **Mesh/Memory Footprint:** `IMPROVED` — Uncompressed user assets reduced from `482.2 mb` to `291.7 mb` (`Mesh 209.1 mb`, `Textures 53.7 mb`), bringing Dev APK size down from `~278 MB` (`HillDrive_Uttarakhand.apk`) to `227.0 MB` (`0.9.3_dev`) / `231.4 MB` (`0.9.4_dev` with new `DevprayagRoute`).

---

## 1. Main Menu Optimization Benchmarks (Measured)

Measured in Play Mode around `MainMenuController.cs` + `MenuOptimizationUtility.cs`:

| Metric | Baseline (Before) | Optimized (After) | Notes |
| :--- | :---: | :---: | :--- |
| **`MenuAwake` Time** | `748.45 ms` | `157.53 ms` | Preloaded `CarSpecSO` dict, `mobileMenuRenderScale = 0.80f` |
| **`MonoHeap` Size** | `140,016 KB` | `88,328 KB` | Preview-only prefabs (no physics/audio/scripts) |
| **Car Switch Time** | `547.29 ms` (`HiluxCar`), `802.00 ms` (`ScorpioCar`), `929.99 ms` (`FortunerCar`) | `0.12 ms` (pooled) | LRU pool (`maxPooledPreviews = 4`) eliminates `Instantiate`/`Destroy` |
| **Switch GC Alloc** | `1,992 KB` (`HiluxCar`) | `0 KB` (pooled) | Zero-alloc switch for cached vehicles |
| **Menu FPS** | Uncapped / hitching | `61 FPS` | Target `60 FPS`, fake `MenuBlobShadow` quad, split `MainMenuStaticCanvas` + `MainMenuCanvas` |

---

## 2. Quality Presets & Mobile Rendering (`QualityPresetController`, `AndroidMobileOptimizer`)

### 2.1 `QualityPresetController` (`Assets/_Project/Scripts/Environment/QualityPresetController.cs`)
Three runtime presets (`MobileQualityPreset` enum):
1. **`BatterySaver30` (`LOW (30 FPS)`):**
   - `targetFrameRate = 30`, `vSyncCount = 0`
   - URP `shadowDistance = 35f`, `renderScale = 0.80f`
   - Terrain: `heightmapPixelError = 9f`, `treeDistance = 220f`, `treeBillboardDistance = 100f`, `detailObjectDistance = 50f`, `basemapDistance = 380f`
2. **`Balanced60` (`BALANCED (60 FPS)` — default):**
   - `targetFrameRate = 60`, `vSyncCount = 0`
   - URP `shadowDistance = 55f`, `renderScale = 0.90f`
3. **`HighFidelity60` (`HIGH (60 FPS)`):**
   - `targetFrameRate = 60`

*(Note: `GameSettings` unified quality prefs to `HillDrive_QualityPreset` with automatic migration from legacy `HillDrive_MobileQualityPreset`.)*

### 2.2 `AndroidMobileOptimizer` (`Assets/_Project/Scripts/Editor/AndroidMobileOptimizer.cs`)
Editor pipeline (`HillDrive/5. Apply Android Mobile Optimizations`) applied:
- GPU Instancing enabled on materials in `Assets/_Project/Materials`.
- `375` textures capped to `1024px` with `ASTC_6x6` compression.
- `18` vehicle FBX models set to `High` mesh compression.
- Terrain tuning: `heightmapPixelError = 6.0f`, `treeDistance = 320f`, `treeBillboardDistance = 130f`, `detailObjectDistance = 75f`, `basemapDistance = 480f`.
- Physics fixed timestep locked at `0.02s` (`50 Hz`).

---

## 3. Object Pooling & Zero-GC Practices

- **Main Menu:** `MainMenuController` LRU pool (`maxPooledPreviews = 4`).
- **Traffic:** `SingleLaneTrafficManager` pools up to `maxActiveVehicles = 8` AI cars under `TrafficPool_Root`.
- **HUD:** `DriveHudController` caches previous telemetry values to avoid per-frame string allocations.

---

## 4. Top 10 Performance Risks (Ranked)

1. **High-Poly Vehicle Meshes (`343.0 mb` Mesh / `creta_hp.fbx` `86.5 mb`):** Un-decimated vehicle FBX models bloat RAM, GPU vertex throughput, and APK size (`278 MB`).
2. **Legacy Traffic `Update()` Raycasts & `FindAnyObjectByType`:** `SingleLaneTrafficCar` runs `RaycastAll` ground snapping + `SphereCastAll` every frame across 8 active AI cars.
3. **Runtime `FindAnyObjectByType` Fallbacks:** Multiple gameplay/UI scripts (`SingleLaneTrafficCar`, `SingleLaneTrafficManager`, `PassingBayRegistry`, `OncomingTrafficCar`, `VehicleSetupPanel`) call `FindAnyObjectByType` in `Awake`/`Start` or when references are null.
4. **64-bit `LayerCollisionMatrix` (`fff...`):** All physics layers collide with all layers in `DynamicsManager.asset`, increasing broadphase physics overhead.
5. **Terrain Tree & Detail Overdraw:** On mid-range Android GPUs, `treeDistance = 320f` and `detailObjectDistance = 75f` in `Balanced60` can still spike fragment/vertex time on dense slopes.
6. **Duplicate Grip Updates (`SurfaceDetector` + `TyreAndSurfaceSystem`):** Both run in `FixedUpdate()` and call `car.SetSurfaceGripMultiplier()`.
7. **Uncompressed Audio Clips (`.wav`):** All 15 clips in `Assets/_Project/Audio/` are `.wav`; mobile builds should ensure Vorbis/ADPCM compression is configured in import settings.
8. **Legacy HUD Overdraw on Secondary Maps:** `HaldwaniNainital.unity` and `HillDrive.unity` have not received the `MainMenu`/Uttarakhand UI cleanup.
9. **Cubemap Memory (`48.5 mb`):** High-res skybox/reflection cubemaps consume ~48.5 MB in `ContentSizeSummary.txt`.
10. **`WheelCollider` Sub-stepping at 50 Hz:** With `Fixed Timestep = 0.02`, physics spikes on low-end phones can hit `Maximum Allowed Timestep = 0.33333334` (up to 16 physics steps per frame).
