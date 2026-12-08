# 07 — Data, Save System, Tests & Build Pipeline

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) — `18/18` EditMode & `18/18` PlayMode tests passing.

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
| `HillDrive_BestClimbSeconds_<Scene>` / `HillDrive_Stars_<Scene>` | `float` / `int` | Best summit times & 1–3 star ratings per map (`RouteProgressManager`) |
| `HillDrive_Language` | `int` | `0 = EN`, `1 = HI` (`LocalizationManager`) |
| `HillDrive_HillStartAssist` / `TyrePsiFront` / `TyrePsiRear` / `ChainsEquipped` | `int` / `float` | Stage A vehicle setup state |
| `HillDrive_Audio_*` | `float` | Master / Engine / SFX / Environment / Music bus volumes (`AudioManager`) |
| `HD_CleanRoad_Master_v2` (+ sub-flags) | `int` | Dev/Editor opt-in clean-road test mode (`0 = OFF` default in `GameplayTestMode`) |

---

## 3. Automated Tests (`Assets/_Project/Tests/EditMode/HillDriveCoreTests.cs`)
Latest verified run: **`9/9 Passed` in EditMode AND `9/9 Passed` in PlayMode**:
1. `AllCarSpecs_HaveSufficientFuelAndValidGears` — PASS
2. `AllVehiclePrefabs_HavePhysicsAndControllers` — PASS
3. `AllMissions_ExistInResources` (`>= 6` assets) — PASS
4. `AllAudioConfigs_DoNotUseImpactThudForGearShift` — PASS
5. `AllAudioConfigs_UseMultipleDistinctEngineClasses` (`>= 4` engine classes) — PASS
6. `AllCarSpecs_HaveValidRhdFpvOffsetsInsideCabin` (strictly below roof, RHD `x > 0.20`) — PASS
7. `AllVehiclePrefabs_HaveNoPlayOnAwakeAudioSources` — PASS
8. `All5TrafficConfigs_ExistInResources` — PASS
9. `UiSfxClips_ExistInResourcesAudio` (`UI_Click`, `UI_Unlock`) — PASS

---

## 4. Android Build Pipeline & Latest APK
- **Unity:** `6000.6.11f1` | **Backend:** IL2CPP | **Arch:** ARM64 | **Min SDK:** API `26` | **Target SDK:** API `36` | **Color Space:** Linear.
- **Build Blocker Fixed:** `Assets/_Project/Fonts/DevanagariFallback SDF.asset` had null `m_AtlasTextures` (`UnassignedReferenceException` failing Android builds); fixed with embedded `64x64` Alpha8 atlas texture.
- **Batch/Menu Builder:** `Assets/_Project/Scripts/Editor/BatchApkBuilder.cs` (`HillDrive/Build Final Test APK`).
- **Latest APK on Disk:** `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk` (`182.04 MB`, built `2026-12-08 05:28:12 AM` — **pre-autopilot stabilization**; a fresh APK build is recommended after reviewing commit `17ff670`).
- **Android Physical Device Testing:** **`NOT TESTED`** (no device connected via ADB).
