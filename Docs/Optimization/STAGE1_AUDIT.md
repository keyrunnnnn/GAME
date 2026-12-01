# Stage 1 — Full Project Optimization Audit

**Baseline:** `HillDrive_0.9.2_dev.apk` = `247,998,286` bytes (~236.5 MB) | Uncompressed Content = `482.2 MB` (`Mesh 343.0 MB`, `Texture2D 63.3 MB`, `Cubemap 48.5 MB`, `Shader 6.4 MB`, `TerrainData 5.1 MB`).
**Assets Scanned:** `1,233` total files in `Assets/`, `541` referenced in build (`4` enabled scenes + `Assets/Resources/`), `568.8 MB` unreferenced on disk.

---

## A. KEEP (Actively Used & Core Gameplay)
- **Scenes (4):** `MainMenu.unity`, `UttarakhandRoute.unity`, `HaldwaniNainital.unity`, `HillDrive.unity`.
- **Core & Vehicle Scripts:** `CarController.cs`, `CarSpecSO.cs`, `VehicleCatalog.cs`, `WheelVisualBinder.cs`, `VehicleThermalSystem.cs`, `HillStartAndChockSystem.cs`, `TyreAndSurfaceSystem.cs`, `SurfaceDetector.cs`, `FuelSystem.cs`, `WaterWadingHandler.cs`, `GameSettings.cs`, `LocalizationManager.cs`.
- **Traffic & World:** `RoadData.cs` (57 bays), `KinematicTrafficAgent.cs`, `EncounterDirector.cs`, `RoadsideLivestock.cs`, `RouteProgressManager.cs`, `WaterCrossingVolume.cs`, `RoadHazardZone.cs`.
- **UI & Camera:** `MainMenuController.cs` (LRU pool), `DriveHudController.cs`, `TouchSteeringWheel.cs`, `HoldButton.cs`, `CameraManager.cs`, `ChaseCameraController.cs`, `FixedAnchorCameraRig.cs`, `DebugPanel.cs`, `StuckProbe.cs`, `GameplayTestMode.cs`.
- **13 Active Playable Vehicles + 15 `CarSpecSO` assets** in `Assets/Resources/CarSpecs/`.
- **Used SourceFiles Assets:** `Assets/SourceFiles/Textures/Skyboxes/SkyDay.png`, `SkySunSet.png`, `SFX_AmbienceClose.ogg` (keep!).

---

## B. OPTIMIZE (Used, But Heavy)
1. **Cubemaps (`48.5 MB` in build):**
   - `Assets/SourceFiles/Textures/Skyboxes/SkyDay.png` (`2048px`, no Android override)
   - `Assets/SourceFiles/Textures/Skyboxes/SkySunSet.png` (`2048px`, no Android override)
   -> Set Android override `1024px` + `ASTC_6x6` (~75% size/RAM reduction).
2. **Textures (`>1024px` or Uncompressed):** `3` used textures >1024px and `2` uncompressed textures in build -> apply Android `1024px` `ASTC_6x6` override.
3. **Audio (`9` used clips):** Currently `DecompressOnLoad`, `forceToMono=False`, no Android override -> set `22050 Hz`, `forceToMono=True` for 3D SFX, `CompressedInMemory`/`Streaming` for loops, `Vorbis` (`0.4` quality) / `ADPCM`.
4. **Vehicle Mesh Draw Calls:** `JimnyCar` (`3,148` renderers), `G63Car` (`715` renderers), `FortunerCar` (`310` renderers) -> merge static non-wheel body meshes per material / enable GPU instancing & strip unused `SingleLaneTrafficManager` references.
5. **`DynamicsManager.asset` Layer Matrix & `QualityPresetController`:** Ensure `BatterySaver30` / `Balanced60` / `HighFidelity60` scale shadows, terrain LOD, and `WheelCollider` substeps cleanly.

---

## C. REMOVE — SAFE (Confirmed Unused / Dead `Resources` / Redundant)
1. **Dead `Resources/` Assets (forced into every APK):**
   - `Assets/Resources/Vehicles/ScorpioCar.prefab` (Classic Scorpio removed from `VehicleCatalog`)
   - `Assets/Resources/Prefabs/Showcase/Showcase_ScorpioCar.prefab` (Classic Scorpio removed)
   - `Assets/Resources/CarSpecs/CarSpec_Scorpio.asset` (Classic Scorpio removed; `LoadCarSpec("ScorpioCar")` maps to `ScorpioNCar`)
   - `Assets/Resources/Vehicles/DefenderCar.prefab` (unavailable; held old Safari fallback)
   - `Assets/Resources/Prefabs/Showcase/Showcase_DefenderCar.prefab` (unavailable; held old Safari fallback)
2. **Legacy `SingleLaneTrafficManager` reference to `Traffic_Creta` (`83.6 MB` `creta_hp.fbx`):** `SingleLaneTrafficManager` is retired by `EncounterDirector` in `UttarakhandRoute.unity`; clearing its `trafficPrefabs` array removes `86.5 MB` `creta_hp.fbx` from the build if unused elsewhere.
3. **Unused Tutorial Videos (`Assets/Tutorials/`):** `2.11 Turn A Cube Into Bridge.webm` (`24.4 MB`), `3.12 Reach The Final Star.webm` (`18.5 MB`), `2.9 Rotate Stairs.webm` (`11.5 MB`), `1.10 Play Mode.webm` (`11.5 MB`), etc. (`Used=False`).
4. **Unused `com.unity.recorder` & `com.unity.cinemachine`:** Check script references (`0` expected) -> remove from `Packages/manifest.json`.

---

## D. INVESTIGATE
- **`Assets/_Project/Models/Vehicles/*.glb` (`112.3 MB` total):** `2022_maruti_suzuki_swift_dzire.glb` (`54.2 MB`), `innova.glb` (`26.7 MB`), `2024_ford_f-150_raptor_r.glb` (`23.1 MB`), `defender .glb` (`8.3 MB`) — `Used=False`, kept on disk for future FBX conversion (not included in APK).
- **High-poly FBXs (`Gypsy 92.3 MB`, `Fortuner 52.7 MB`, `ScorpioN 51.6 MB`, `Hilux 37.1 MB`, `Safari 33.0 MB`):** Requires offline Blender decimation if targeting `< 150 MB` APK without asset packs.
