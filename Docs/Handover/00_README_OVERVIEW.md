# 00. Project Overview — HillDrive: Uttarakhand

## 1. Concept & Target Platform
- **Game Concept:** 3D off-road hill-driving and expedition simulator set on narrow Himalayan single-lane mountain roads (Uttarakhand / Haldwani-Nainital / Himalayan Foothills). Features steep climbs, hairpin switchbacks, soft shoulders, sheer cliff edges, river crossings, broken road patches, oncoming mountain traffic, and realistic vehicle systems (thermal brake fade, engine overheating, tyre pressure, snow chains, hill-start assist, and wheel chock).
- **Target Platform:** Android (ARM64, Landscape).
- **Company / Product Name:** `Digitastic` / `HillDrive` (`ProjectSettings/ProjectSettings.asset`).
- **Version / Bundle:** `bundleVersion = 4.0.1`, `AndroidBundleVersionCode = 1` (`ProjectSettings/ProjectSettings.asset`).
- **Unity Version:** `6000.6.11f1` (`34837772f4f8`) (`ProjectSettings/ProjectVersion.txt`).
- **Render Pipeline:** Universal Render Pipeline (URP) `17.6.0` (`Assets/SourceFiles/Settings/Mobile_RPAsset.asset`).
- **Scripting Backend & Target API:**
  - Scripting Backend: IL2CPP (`BuildOptions.Il2CPP`, ARM64 `AndroidTargetArchitectures: 2`).
  - Min SDK: Android 8.0 (`AndroidMinSdkVersion: 26`); Target SDK: Automatic (`AndroidTargetSdkVersion: 0`).
  - Color Space: Linear (`m_ActiveColorSpace: 1`).

## 2. Scenes & Build Settings Order
From `ProjectSettings/EditorBuildSettings.asset`:
| Index | Scene Path | Enabled | Role | Status |
| :---: | :--- | :---: | :--- | :--- |
| 0 | `Assets/_Project/Scenes/MainMenu.unity` | Yes | Home screen, 3D turntable car selector, map & settings drawers | WORKING (optimized) |
| 1 | `Assets/_Project/Scenes/UttarakhandRoute.unity` | Yes | **Primary focus map** — 7.40 km (7,404 m) 3-ridge Himalayan route | WORKING (enhanced visuals, Indian IRC signs, AI R1–R2 done, R3–R5 pending) |
| 2 | `Assets/_Project/Scenes/HaldwaniNainital.unity` | Yes | 2.6 km Haldwani–Nainital mountain climb | WORKING (repaired; uses older HUD layout) |
| 3 | `Assets/_Project/Scenes/HillDrive.unity` | Yes | 4.6 km Himalayan Foothills original route | WORKING (repaired; uses older HUD layout) |
| 4 | `Assets/_Project/Scenes/DevprayagRoute.unity` | Yes | **New reference-matched map** — 2.23 km (2,233 m) sculpted valley, steel truss bridge, hairpin mirror, river crossing | WORKING (built via `DevprayagRouteGenerator.cs`) |

## 3. Installed Packages (`Packages/manifest.json`)
| Package | Version | Actually Used? | Notes |
| :--- | :---: | :---: | :--- |
| `com.unity.render-pipelines.universal` | `17.6.0` | **Yes** | Active URP pipeline (`Mobile_RPAsset.asset`, `Mobile_Renderer.asset`) |
| `com.unity.inputsystem` | `1.20.1` | **Yes** | `InputSystemUIInputModule`, `Keyboard`, `Accelerometer` in `CarInputProvider.cs` |
| `com.unity.splines` | `2.9.2` | **Yes** | `SplineContainer` / `SplineUtility` for roads, checkpoints, `RoadData`, `SurfaceDetector` |
| `com.unity.ugui` | `2.6.0` | **Yes** | All runtime HUD, MainMenu, and TextMeshPro UI |
| `com.unity.pipeline` | `1.0.1` | **Editor/MCP** | Automation/build pipeline tooling |
| `com.unity.ide.rider` / `visualstudio` | `3.1.0` / `2.0.27` | **IDE** | IDE integration |

*(Removed unused packages: `com.unity.cinemachine`, `com.unity.recorder`, `com.unity.learn.iet-framework`.)*

## 4. `Assets/` Folder Structure
- `Assets/_Project/`: All project-authored code, scenes, data, materials, audio, terrain, and models.
  - `_Project/Data/CarSpecs/`: `CarSpecSO` ScriptableObject assets (`CarSpec_Thar.asset`, `CarSpec_Bolero.asset`, `CarSpec_Alto.asset`, `CarSpec_Wrangler.asset`, `CarSpec_Duster.asset`, `CarSpec_G63.asset`).
  - `_Project/Audio/`: Synthesized/custom `.wav` clips (ignition, engine loop, horn, birds, wind, river, splash, wading, gravel, impact, cliff beep).
  - `_Project/Materials/`: Road, shoulder, sheer-curb, blob shadow, water, and vehicle materials (`PhysicMaterial_SoftShoulder`, `PhysicMaterial_PavedAsphalt`).
  - `_Project/Models/`: Imported 3D `.fbx` / `.obj` vehicle assets (17 vehicles + Thar) and props.
  - `_Project/Prefabs/`: Environment prefabs, 17 `Traffic_*.prefab` assets, river crossing & roadblock prefabs.
  - `_Project/Scenes/`: `MainMenu.unity`, `UttarakhandRoute.unity`, `HaldwaniNainital.unity`, `HillDrive.unity`.
  - `_Project/Scripts/`: All C# runtime and Editor scripts (`Camera`, `Core`, `Editor`, `Environment`, `Gameplay`, `Input`, `UI`, `Vehicle`).
  - `_Project/Terrain/`: TerrainData assets and generated road/shoulder mesh assets.
  - `_Project/UI/`: UI sprites (`SteeringWheel.png`, `MenuBlobShadow.png`).
- `Assets/Resources/`: Runtime-loaded assets via `Resources.Load`:
  - `Resources/Vehicles/`: 15 playable vehicle prefabs (`TharCar.prefab` .. `AltoCar.prefab`).
  - `Resources/Prefabs/Showcase/`: 15 visual-only menu preview prefabs (`Showcase_TharCar.prefab` .. `Showcase_AltoCar.prefab`).
- `Assets/SourceFiles/`: Template/starter URP settings, skyboxes, and unused starter SFX/robot files.
- `Assets/Audio/`, `Materials/`, `Prefabs/`, `Scenes/`, `Skyboxes/`, `UI/`, `VFX/`: Legacy/template root folders; active project assets live under `Assets/_Project/` and `Assets/Resources/`.
- `Assets/TextMesh Pro/`: TMP fonts and settings (`LiberationSans SDF`).
