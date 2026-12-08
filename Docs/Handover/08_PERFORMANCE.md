# 08 — Performance & Mobile Optimization

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`)

---

## 1. Current Android Rendering & Runtime Configuration
- **URP Asset:** `Assets/_Project/Settings/HillDrive_URP_Asset.asset` (`renderScale = 0.95`, `msaa = 2`, `shadowDistance = 75`, `shadowCascades = 2`, `hdr = True`, `mainLightShadows = True`, `addLightShadows = False`).
- **Quality Presets (`QualityPresetController.cs`):**
  - `BatterySaver30` (`LOW 30 FPS`): `renderScale=0.85`, `shadowDist=45`, `msaa=1`, `heightmapPixelError=9`.
  - `Balanced60` (`BALANCED 60 FPS`, default): `renderScale=0.95`, `shadowDist=75`, `msaa=2`, `heightmapPixelError=6`.
  - `HighFidelity60` (`HIGH 60 FPS`): `renderScale=1.0`, `shadowDist=110`, `msaa=4`, `heightmapPixelError=4.5`.
  - **Fix Applied (`TECH-003`):** Guarded URP asset mutations with `!Application.isEditor` so Editor PlayMode no longer dirties `HillDrive_URP_Asset.asset` in Git.
- **Resources Folder Footprint:** `Assets/Resources/` is compact at **`10.58 MB`**.
- **Latest APK Size:** `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk` = **`188.28 MB`** (`197,427,216` bytes, rebuilt `2026-12-08 18:54:41`; prior baseline `182.04 MB`).
- **Auxiliary Light Shadows:** Disabled shadow casting on non-directional lights across all 5 gameplay scenes.

---

## 2. Measured Main Menu Benchmarks (Preserved)
- `MenuAwake`: `748.45 ms -> 157.53 ms` (`MonoHeap`: `140 MB -> 88 MB`).
- Pooled car switch (`maxPooledPreviews = 4`): `547–930 ms -> 0.12 ms` (`0 KB` GC).

---

## 3. Android Vehicle & Scene Optimization Status (`PERF-001` & `PERF-002` — RESOLVED)
1. **Player Vehicles (`PERF-001` — RESOLVED):** All 10 high-poly playable vehicles reduced to `<= 64,324` LOD0 triangles and `<= 8` LOD0 MeshRenderers with 3-level `LODGroup`s (`Builds/PerfAfter.json`):
   - `FortunerCar`: `1,239,901 -> 59,369` LOD0 tris | `329 -> 6` LOD0 MRs | `bound=True`
   - `AltoCar`: `696,774 -> 64,324` LOD0 tris | `216 -> 8` LOD0 MRs | `bound=True`
   - `GypsyCar`: `637,894 -> 64,324` LOD0 tris | `102 -> 8` LOD0 MRs | `bound=True`
   - `SafariCar`: `502,128 -> 63,874` LOD0 tris | `74 -> 7` LOD0 MRs | `bound=True`
   - `HiluxCar`: `428,678 -> 63,661` LOD0 tris | `70 -> 7` LOD0 MRs | `bound=True`
   - `ScorpioNCar`: `394,466 -> 64,005` LOD0 tris | `89 -> 8` LOD0 MRs | `bound=True`
   - `JimnyCar`: `284,232 -> 55,207` LOD0 tris | `142 -> 5` LOD0 MRs (`17` total) | `bound=True`
   - `G63Car`: `188,873 -> 51,540` LOD0 tris | `53 -> 5` LOD0 MRs | `bound=True`
   - `RaptorCar`: `170,466 -> 61,448` LOD0 tris | `39 -> 5` LOD0 MRs | `bound=True`
   - `TharCar`: `141,424 -> 64,250` LOD0 tris | `43 -> 8` LOD0 MRs | `bound=True`
   - Untouched compliant vehicles: `BoleroCar` (`35k`), `DusterCar` (`38k`), `WranglerCar` (`49k`).
2. **Environment Prop `LODGroup`s (`PERF-002` — RESOLVED on prefab-backed scenes):** Added `LODGroup`s to `12` environment prop prefabs (`HillDrive`: `1,861` LODGroups; `HaldwaniNainital`: `1,399` LODGroups; `DevprayagRoute`: `225` LODGroups; `UttarakhandRoute`: `0` unpacked).
3. **Unshipped Raw Source Models (`TECH-001` — RESOLVED):** `Creta` (`87.7 MB` FBX + `37.4 MB` textures), `SwiftDzire` (`56.8 MB` GLB), and `Innova` (`28.0 MB` GLB) archived to `RawModels_Archive/` outside `Assets/`.
4. **Real-Device Android Profiling (`NOT TESTED`):** 15-minute FPS pacing, GPU frame time, PSS memory peak, and thermal throttling on mid-range ARM64 hardware have not been measured yet.
