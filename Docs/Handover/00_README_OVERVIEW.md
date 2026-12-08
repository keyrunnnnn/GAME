# 00. Project Overview — HillDrive: Uttarakhand

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`)  
**Active Branch / Baseline Commit:** `fix/autopilot-all-v2` (branched from `perf/perf-001-vehicle-decimation` @ `perf-001-done`)

## 1. Concept & Target Platform
- **Game Concept:** 3D off-road hill-driving and expedition simulator set across 5 Himalayan mountain routes in Uttarakhand (`UttarakhandRoute`, `HaldwaniNainital`, `HillDrive`, `DevprayagRoute`, `JoshimathBugyalRoute`). Features steep climbs, hairpin switchbacks, soft shoulders, sheer cliff edges, river crossings, broken road patches, unified oncoming/same-direction mountain traffic, 13 drivable Indian/off-road vehicles, 9-category vehicle customization, progression/missions economy, and realistic vehicle systems (thermal brake fade, engine overheating, tyre pressure, snow chains, hill-start assist, and wheel chock).
- **Target Platform:** Android (ARM64, Landscape).
- **Company / Product Name:** `Digitastic` / `HillDrive` (`ProjectSettings/ProjectSettings.asset`).
- **Version / Bundle:** `bundleVersion = 4.0.1`, `AndroidBundleVersionCode = 1`.
- **Unity Version:** `6000.6.11f1` (`ProjectSettings/ProjectVersion.txt`).
- **Render Pipeline:** Universal Render Pipeline (URP) `17.6.0` (`Assets/_Project/Settings/HillDrive_URP_Asset.asset`).
- **Scripting Backend & Target API:**
  - Scripting Backend: IL2CPP (`ARM64`, `AndroidTargetArchitectures: ARM64`).
  - Min SDK: Android 8.0 (`API 26`); Target SDK: `API 36` / Automatic.
  - Color Space: Linear (`m_ActiveColorSpace: 1`).
- **Automated Test Suite:** `18/18 Passed` in both EditMode and PlayMode (`Assets/_Project/Tests/EditMode/HillDriveCoreTests.cs`).
- **Recent Cleanups:** Completed `PERF-001` vehicle decimation (`10/10` high-poly vehicles reduced to `<= 64.3k` LOD0 tris and `<= 8` LOD0 MRs), `PERF-002` environment prop `LODGroup`s (`12` prefabs across `HillDrive`, `HaldwaniNainital`, `DevprayagRoute`), `A1` dead legacy drivetrain removal (`CarController.cs` `1005 -> 855` lines), `A2` raw model archival (`Creta`, `Innova`, `SwiftDzire` moved to `RawModels_Archive/`), and `A3` removal of 6 legacy duplicate `CarSpecSO` assets.

## 2. Scenes & Build Settings Order
From `ProjectSettings/EditorBuildSettings.asset` (all 6 enabled; `0` missing scripts, `0` broken materials, `0` unintended `playOnAwake` audio sources across all 6 scenes):
| Index | Scene Path | Enabled | Route Length | Role & Current Status |
| :---: | :--- | :---: | :---: | :--- |
| 0 | `Assets/_Project/Scenes/MainMenu.unity` | Yes | — | Redesigned right-side 5-button menu (`VerticalLayoutGroup`), interactive 3D turntable, full-screen Route Selector (all 5 maps + `< BACK`), full-screen Settings (Quality, Steering Side, Oncoming Traffic toggle), 9-category Customize panel, top-left Progression/Missions HUD pill. |
| 1 | `Assets/_Project/Scenes/UttarakhandRoute.unity` | Yes | `7,408 m` (`7.41 km`) | **Primary map** — 3-ridge Alaknanda gorge route, 38 passing bays, unified `EncounterDirector` (`TrafficConfig_Uttarakhand`), legacy traffic deactivated, weather VFX materials fixed. Live PlayMode verified (`0` errors, `0` warnings; full manual drive `NOT TESTED`). |
| 2 | `Assets/_Project/Scenes/HaldwaniNainital.unity` | Yes | `2,554 m` (`2.55 km`) | Haldwani–Nainital climb, unified `EncounterDirector` (`TrafficConfig_HaldwaniNainital`, 19 traffic prefabs), weather VFX materials fixed. Full manual drive `NOT TESTED`. |
| 3 | `Assets/_Project/Scenes/HillDrive.unity` | Yes | `4,635 m` (`4.64 km`) | Foothills ascent route, unified `EncounterDirector` (`TrafficConfig_HillDrive`, 19 traffic prefabs), weather VFX materials fixed. Full manual drive `NOT TESTED`. |
| 4 | `Assets/_Project/Scenes/DevprayagRoute.unity` | Yes | `2,233 m` (`2.23 km`) | Sculpted valley & steel truss bridge route, unified `EncounterDirector` (`TrafficConfig_Devprayag`, 19 traffic prefabs), legacy traffic deactivated, weather VFX materials fixed. Full manual drive `NOT TESTED`. |
| 5 | `Assets/_Project/Scenes/JoshimathBugyalRoute.unity` | Yes | `3,655 m` (`3.66 km`) | High-altitude alpine meadow & river ford route, `CarInputController` added & wired (`MAP-001` fixed), unified `EncounterDirector` (`TrafficConfig_JoshimathBugyal`, 19 traffic prefabs). Live PlayMode verified (`0` errors, `0` warnings; full manual drive `NOT TESTED`). |

## 3. Installed Packages (`Packages/manifest.json`)
| Package | Version | Actually Used? | Notes |
| :--- | :---: | :---: | :--- |
| `com.unity.render-pipelines.universal` | `17.6.0` | **Yes** | Active URP pipeline (`HillDrive_URP_Asset.asset`) |
| `com.unity.inputsystem` | `1.20.1` | **Yes** | `InputSystemUIInputModule`, `Keyboard`, `Accelerometer` in `CarInputProvider.cs` |
| `com.unity.splines` | `2.9.2` | **Yes** | `SplineContainer` / `SplineUtility` for roads, checkpoints, `RoadData`, `SurfaceDetector` |
| `com.unity.ugui` | `2.6.0` | **Yes** | All runtime HUD, MainMenu, Customize panel, and TextMeshPro UI |
| `com.unity.pipeline` | `1.0.1` | **Editor/MCP** | Automation/MCP tooling |
| `com.unity.ide.rider` / `visualstudio` | `3.1.0` / `2.0.27` | **IDE** | IDE integration |

*(Removed unused packages: `com.unity.cinemachine`, `com.unity.recorder`, `com.unity.learn.iet-framework`.)*

## 4. `Assets/` Folder Structure
- `Assets/_Project/`: All project-authored code, scenes, data, materials, audio, terrain, fonts, and models.
  - `_Project/Audio/`: Engine, ignition, horn, wind, birds, river, splash, wading, gravel, impact, cliff beep `.wav` clips.
  - `_Project/Fonts/`: TMP fallback fonts (`DevanagariFallback SDF.asset` — embedded `64x64` Alpha8 atlas fixed for clean Android builds).
  - `_Project/Materials/`: Road, shoulder, sheer-curb, water, vehicle, and weather particle materials (`Mat_Weather_Rain.mat`, `Mat_Weather_Snow.mat`).
  - `_Project/Models/`: Source 3D `.fbx` / `.obj` / `.glb` / `.dae` vehicle and environment models.
  - `_Project/Prefabs/`: Environment prefabs, 19 `Traffic_*.prefab` assets (cleaned of stray player controllers & `playOnAwake`), river crossing & roadblock prefabs.
  - `_Project/Scenes/`: `MainMenu` + 5 gameplay route scenes.
  - `_Project/Scripts/`: `Audio`, `Camera`, `Core`, `Editor`, `Environment`, `Gameplay` (including `Traffic`), `Input`, `Progression`, `UI`, `Vehicle`.
  - `_Project/Settings/`: `HillDrive_URP_Asset.asset` and volume profiles.
  - `_Project/Tests/EditMode/`: `HillDriveCoreTests.cs` (`6` automated tests).
- `Assets/Resources/` (`10.58 MB` total):
  - `Resources/Vehicles/`: **13** playable vehicle prefabs (`AltoCar`..`WranglerCar`), each with its own `CarSpecSO` assigned, `playOnAwake=false`, and clean `CarLightsController` refs. (`DefenderCar` and `IsuzuCar` preserved as `IsAvailable = false` in `VehicleCatalog`).
  - `Resources/Prefabs/Showcase/`: Lightweight visual-only showcase prefabs for MainMenu turntable.
  - `Resources/CarSpecs/`: 15 `CarSpecSO` assets with calibrated Indian RHD `fpvCameraLocalOffset`.
  - `Resources/AudioConfigs/`: 13 `VehicleAudioConfigSO` assets (cleaned of `Impact_Thud` on `gearShiftClip`).
  - `Resources/TrafficConfigs/`: 5 `MapTrafficConfigSO` assets (one per gameplay map).
  - `Resources/Missions/`: **6** `MissionConfigSO` assets (`CompleteRoute`, `NoFallClimb`, `TimeTrial`, `DistanceMilestone`).
