# 03. Performance, Data, Save & Build Pipeline

**Last Updated:** 2026-12-08 (fix/autopilot-all-v2 + LODGroup Retrofit, APK 191.27 MB @ 19:30:14)

---

# 07 â€” Data, Save System, Tests & Build Pipeline

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) â€” `18/18` EditMode & `18/18` PlayMode tests passing.

---

## 1. Vehicle Data & ScriptableObjects
- **Playable Vehicles (`Assets/Resources/Vehicles/`):** **13** available drivable prefabs (`AltoCar`, `BoleroCar`, `DusterCar`, `FortunerCar`, `G63Car`, `GypsyCar`, `HiluxCar`, `JimnyCar`, `RaptorCar`, `SafariCar`, `ScorpioNCar`, `TharCar`, `WranglerCar`). `DefenderCar` and `IsuzuCar` are intentionally preserved as `IsAvailable = false` in `VehicleCatalog`.
- **`CarSpecSO` (`Assets/Resources/CarSpecs/`):** 15 assets with physics, thermal, fuel, and calibrated RHD `fpvCameraLocalOffset`. Every playable prefab now has its own matching `CarSpecSO` serialized directly (fixed `JimnyCar` previously referencing `CarSpec_Thar` and 12 `NO_SPEC` prefabs). *(Note: 6 legacy duplicate specs still exist in `Assets/_Project/Data/CarSpecs/`.)*
- **`VehicleAudioConfigSO` (`Assets/Resources/AudioConfigs/`):** 13 configs (all `Impact_Thud` `gearShiftClip` refs cleared).
- **`MapTrafficConfigSO` (`Assets/Resources/TrafficConfigs/`):** 5 configs (`TrafficConfig_Uttarakhand`, `TrafficConfig_JoshimathBugyal`, `TrafficConfig_Devprayag`, `TrafficConfig_HaldwaniNainital`, `TrafficConfig_HillDrive`) wired to all 5 gameplay scenes.
- **`MissionConfigSO` (`Assets/Resources/Missions/`):** 6 mission assets (`mission_first_summit`, `mission_uttarakhand_clean`, `mission_devprayag_speed`, `mission_nainital_climb`, `mission_bugyal_clean`, `mission_distance_25km`).

---

## 2. Save System (`PlayerPrefs` + Versioned JSON)
| Key | Type | Purpose / Owner |
| :--- | :---: | :--- |
| `HillDrive_PlayerProgression_v1` | `JSON string` | Versioned progression save (`saveVersion`, `coins`, `xp`, `totalDistanceKm`, `totalDriveSeconds`, `ownedVehicleIds`, `missionProgress`) with legacy star migration (`PlayerProgressionManager`) |
| `HillDrive_OncomingTraffic` | `int` | `1 = ON` (default), `0 = OFF` (`EncounterDirector`, MainMenu & HUD toggles) |
| `HillDrive_VehicleIndex` / `HillDrive_VehicleCatalogVer` | `int` | Selected vehicle index & v2 catalog migration (`VehicleCatalog`) |
| `HillDrive_SteeringSide` / `HillDrive_SteeringControlMode` / `HillDrive_SteerSens` | `int` / `float` | Steering side, mode (Wheel/Tilt/Buttons), sensitivity (`CarInputProvider`) |
| `HillDrive_QualityPreset` | `int` | `0 = Low (30)`, `1 = Balanced (60)`, `2 = High (60)` (`QualityPresetController`) |
| `HillDrive_CameraMode` | `int` | Persisted Chase / FPV camera selection (`CameraManager`) |
| `HillDrive_BestClimbSeconds_<Scene>` / `HillDrive_Stars_<Scene>` | `float` / `int` | Best summit times & 1â€“3 star ratings per map (`RouteProgressManager`) |
| `HillDrive_Language` | `int` | `0 = EN`, `1 = HI` (`LocalizationManager`) |
| `HillDrive_HillStartAssist` / `TyrePsiFront` / `TyrePsiRear` / `ChainsEquipped` | `int` / `float` | Stage A vehicle setup state |
| `HillDrive_Audio_*` | `float` | Master / Engine / SFX / Environment / Music bus volumes (`AudioManager`) |
| `HD_CleanRoad_Master_v2` (+ sub-flags) | `int` | Dev/Editor opt-in clean-road test mode (`0 = OFF` default in `GameplayTestMode`) |

---

## 3. Automated Tests (`Assets/_Project/Tests/EditMode/HillDriveCoreTests.cs`)
Latest verified run: **`9/9 Passed` in EditMode AND `9/9 Passed` in PlayMode**:
1. `AllCarSpecs_HaveSufficientFuelAndValidGears` â€” PASS
2. `AllVehiclePrefabs_HavePhysicsAndControllers` â€” PASS
3. `AllMissions_ExistInResources` (`>= 6` assets) â€” PASS
4. `AllAudioConfigs_DoNotUseImpactThudForGearShift` â€” PASS
5. `AllAudioConfigs_UseMultipleDistinctEngineClasses` (`>= 4` engine classes) â€” PASS
6. `AllCarSpecs_HaveValidRhdFpvOffsetsInsideCabin` (strictly below roof, RHD `x > 0.20`) â€” PASS
7. `AllVehiclePrefabs_HaveNoPlayOnAwakeAudioSources` â€” PASS
8. `All5TrafficConfigs_ExistInResources` â€” PASS
9. `UiSfxClips_ExistInResourcesAudio` (`UI_Click`, `UI_Unlock`) â€” PASS

---

## 4. Android Build Pipeline & Latest APK
- **Unity:** `6000.6.11f1` | **Backend:** IL2CPP | **Arch:** ARM64 | **Min SDK:** API `26` | **Target SDK:** API `36` | **Color Space:** Linear.
- **Build Blocker Fixed:** `Assets/_Project/Fonts/DevanagariFallback SDF.asset` had null `m_AtlasTextures` (`UnassignedReferenceException` failing Android builds); fixed with embedded `64x64` Alpha8 atlas texture.
- **Batch/Menu Builder:** `Assets/_Project/Scripts/Editor/BatchApkBuilder.cs` (`HillDrive/Build Final Test APK`).
- **Latest APK on Disk:** `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk` (`182.04 MB`, built `2026-12-08 05:28:12 AM` â€” **pre-autopilot stabilization**; a fresh APK build is recommended after reviewing commit `17ff670`).
- **Android Physical Device Testing:** **`NOT TESTED`** (no device connected via ADB).

---

# 08 â€” Performance & Mobile Optimization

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
- Pooled car switch (`maxPooledPreviews = 4`): `547â€“930 ms -> 0.12 ms` (`0 KB` GC).

---

## 3. Android Vehicle & Scene Optimization Status (`PERF-001` & `PERF-002` â€” RESOLVED)
1. **Player Vehicles (`PERF-001` â€” RESOLVED):** All 10 high-poly playable vehicles reduced to `<= 64,324` LOD0 triangles and `<= 8` LOD0 MeshRenderers with 3-level `LODGroup`s (`Builds/PerfAfter.json`):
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
2. **Environment Prop `LODGroup`s (`PERF-002` â€” RESOLVED on prefab-backed scenes):** Added `LODGroup`s to `12` environment prop prefabs (`HillDrive`: `1,861` LODGroups; `HaldwaniNainital`: `1,399` LODGroups; `DevprayagRoute`: `225` LODGroups; `UttarakhandRoute`: `0` unpacked).
3. **Unshipped Raw Source Models (`TECH-001` â€” RESOLVED):** `Creta` (`87.7 MB` FBX + `37.4 MB` textures), `SwiftDzire` (`56.8 MB` GLB), and `Innova` (`28.0 MB` GLB) archived to `RawModels_Archive/` outside `Assets/`.
4. **Real-Device Android Profiling (`NOT TESTED`):** 15-minute FPS pacing, GPU frame time, PSS memory peak, and thermal throttling on mid-range ARM64 hardware have not been measured yet.


---

## Latest Verified Upgrades (2026-12-08 19:30)
- **LODGroup Retrofit (PERF-002):**
  - UttarakhandRoute:  % -> 10.8% (725/6,729 MRs covered, 31/31 critical props skipped)
  - JoshimathBugyalRoute: 12.2% -> 31.7% (206/649 MRs covered, 24/24 critical props skipped)
  - DevprayagRoute: 62.9% (704/1,120 MRs, unchanged)
  - HaldwaniNainital: 92.1% (3,168/3,441 MRs, unchanged)
  - HillDrive: 94.7% (4,572/4,826 MRs, unchanged)
- **Automated Tests:** 18/18 EditMode & 18/18 PlayMode passing (HillDriveCoreTests.cs)
- **Latest APK:** Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk = **191.27 MB** (200,562,536 bytes, built 2026-12-08 19:30:14)


---

## Latest Build & UX / Performance Pass (2026-12-08 21:59:58)

- **APK Output:** `Builds/HillDrive_Uttarakhand.apk` — **112.83 MB** (down from `188.28 MB` / `191.27 MB`).
- **Phase 1 (Physics & Controls):**
  - `SurfaceDetector.cs` & `TyreAndSurfaceSystem.cs`: Soft shoulder & dirt rolling drag/grip tuned (`softShoulderGripMultiplier = 0.80f`, `softShoulderDragForce = 380f`, `softShoulderSinkForce = 450f`, `SoftShoulder` rolling drag `280f -> 90f`) for mild `10–15%` speed loss.
  - `CarController.cs` & `CarInputProvider.cs`: High-speed steering damping (`> 40 km/h` cuts max steer by `58%`, `highSpeedMaxSteerAngle = 8.0f`, `steeringSmoothSpeed = 4.2f`), quadratic steering curve, default sensitivity `0.75f`, and **Hold-to-Reverse** (Gas always forward, Brake only brakes, Reverse only while held).
- **Phase 2 (FPV Camera):**
  - `FixedAnchorCameraRig.cs` & `TouchOrbitZone.cs`: `baseFov` `65 -> 76`, `maxFov` `78 -> 86`, chassis-stabilized horizon pitch, pulled back/upright offset, and touch free-look (`-75..+75°` yaw, `-25..+25°` pitch, exponential reset on release).
- **Phase 3 (HUD & Settings):**
  - `GameSettings.cs`, `TouchSteeringWheel.cs`, `MainMenuController.cs`: Added `SteeringSize` (`0.8x–1.2x`) slider in Settings.
  - `CarInputProvider.cs`: Horn button locked to Left side (`(130, 430)`), left-side buttons set to `150/255` alpha.
- **Phase 4 (AI Traffic):**
  - `KinematicTrafficAgent.cs`: Subscribed to `CarEffectsController.OnPlayerHornHonked`; same-direction AI within `55m` ahead pulls to nearest passing bay/shoulder (`TuckIn`), waits for player to pass (`WaitForPass`), and resumes cruising (`ExitBay`).
- **Phase 5 (URP & Thermal):**
  - `HillDrive_URP_Asset.asset` & `QualityPresetController.cs`: `Balanced60` updated to `30 FPS` (`Application.targetFrameRate = 30`, `renderScale = 0.80`, `shadowDistance = 45`, `MSAA = 1`, `m_AdditionalLightShadowsSupported = 0`).
