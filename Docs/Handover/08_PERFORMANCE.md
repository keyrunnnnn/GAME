# 08 — Performance & Mobile Optimization

**Last Updated:** 2026-12-08 (`feature/full-autopilot-stabilization`, commit `17ff670`)

---

## 1. Current Android Rendering & Runtime Configuration
- **URP Asset:** `Assets/_Project/Settings/HillDrive_URP_Asset.asset` (`renderScale = 0.95`, `msaa = 2`, `shadowDistance = 75`, `shadowCascades = 2`, `hdr = True`, `mainLightShadows = True`, `addLightShadows = False`).
- **Quality Presets (`QualityPresetController.cs`):**
  - `BatterySaver30` (`LOW 30 FPS`): `renderScale=0.85`, `shadowDist=45`, `msaa=1`, `heightmapPixelError=9`.
  - `Balanced60` (`BALANCED 60 FPS`, default): `renderScale=0.95`, `shadowDist=75`, `msaa=2`, `heightmapPixelError=6`.
  - `HighFidelity60` (`HIGH 60 FPS`): `renderScale=1.0`, `shadowDist=110`, `msaa=4`, `heightmapPixelError=4.5`.
  - **Fix Applied (`TECH-003`):** Guarded URP asset mutations with `!Application.isEditor` so Editor PlayMode no longer dirties `HillDrive_URP_Asset.asset` in Git.
- **Resources Folder Footprint:** `Assets/Resources/` is compact at **`10.58 MB`**.
- **Latest APK Size:** `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk` = **`182.04 MB`** (down from `278.34 MB` early baseline / `235.08 MB` `0.9.12_dev`).
- **Auxiliary Light Shadows:** Disabled shadow casting on non-directional lights across all 5 gameplay scenes.

---

## 2. Measured Main Menu Benchmarks (Preserved)
- `MenuAwake`: `748.45 ms -> 157.53 ms` (`MonoHeap`: `140 MB -> 88 MB`).
- Pooled car switch (`maxPooledPreviews = 4`): `547–930 ms -> 0.12 ms` (`0 KB` GC).

---

## 3. Top Remaining Android Performance Hazards (Measured Dec 8, 2026)
1. **High-Poly / High-Draw-Call Player Vehicles (`PERF-001` — HIGH RISK):**
   - `FortunerCar`: **`1,239,901` triangles**, `329` MeshRenderers.
   - `JimnyCar`: **`3,290` MeshRenderers** (`1,790` on wheels alone!), `602,006` triangles.
   - `G63Car`: **`764` MeshRenderers**, `377,566` triangles.
   - `AltoCar`: `696,774` triangles (`216` MRs) | `GypsyCar`: `637,894` tris | `SafariCar`: `502,128` tris | `HiluxCar`: `428,678` tris | `ScorpioNCar`: `394,466` tris.
   - Only `BoleroCar` (`35k`), `DusterCar` (`38k`), and `WranglerCar` (`49k`) currently meet `< 80k` mobile triangle targets.
2. **Scene Renderer Counts & Missing LODGroups (`PERF-002` — HIGH RISK):**
   - `UttarakhandRoute`: `5,751` MeshRenderers, `0` LODGroups.
   - `HillDrive`: `4,826` MeshRenderers, `0` LODGroups.
   - `HaldwaniNainital`: `3,441` MeshRenderers, `0` LODGroups.
   - `DevprayagRoute`: `1,120` MeshRenderers, `0` LODGroups.
3. **Large Unshipped Raw Source Models in `Assets/` (`TECH-001`):** `Creta` (`83.6 MB` + `31.2 MB` normal map), `SwiftDzire` (`54.2 MB`), `Innova` (`26.7 MB`) bloat repository/import time.
4. **Real-Device Android Profiling (`NOT TESTED`):** 15-minute FPS pacing, GPU frame time, PSS memory peak, and thermal throttling on mid-range ARM64 hardware have not been measured yet.
