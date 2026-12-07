# Project Inventory — Hill Drive Uttarakhand

**Audit Date:** 8 Dec 2026  
**Unity Version:** `6000.6.11f1` (`34837772f4f8`)  
**Render Pipeline:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.6.0`) — `HillDrive_URP_Asset.asset`  
**Target Platform:** Android (`ARM64` / `IL2CPP`, Min SDK `26`, Target SDK `36`, `bundleVersion` `0.9.11`, `versionCode` `11`)  
**Git State:** Commit `b2ce094` + uncommitted local changes

---

## 1. Installed Packages (`Packages/manifest.json`)
- `com.unity.render-pipelines.universal`: `17.6.0`
- `com.unity.inputsystem`: `1.20.1`
- `com.unity.splines`: `2.9.2`
- `com.unity.ugui`: `2.6.0`
- `com.unity.test-framework`: `1.4.5`
- `com.unity.pipeline`: `1.0.1`
- `com.unity.ide.rider`: `3.1.0`, `com.unity.ide.visualstudio`: `2.0.27`
- Built-in Unity modules (`physics`, `terrain`, `terrainphysics`, `audio`, `ai`, `particlesystem`, `vehicles`, `ui`, `unityanalytics`, etc.)
- **Notable Absences:** No third-party vehicle physics SDK (e.g., Edy's/NWH), no Firebase Crashlytics/Analytics SDK, no Addressables.

---

## 2. Scene Inventory (`Assets/_Project/Scenes/`)

| Scene | Size | Purpose | Build Enabled |
|---|---:|---|:---:|
| `MainMenu.unity` | `0.35 MB` | 3D Himalayan showroom, vehicle turntable, 5-button menu, CustomizePanel, Route & Settings drawers | Yes |
| `UttarakhandRoute.unity` | `25.54 MB` | Flagship 7.35+ km Alaknanda gorge highway, dynamic weather, modern + legacy traffic | Yes |
| `JoshimathBugyalRoute.unity` | `1.39 MB` | 3.65 km 6-biome expedition (Checkpost, Tea Gardens, Hairpins, River Ford, Snow Gorge, Bugyal) | Yes |
| `DevprayagRoute.unity` | `1.88 MB` | 2.23–3.2 km Himalayan valley route with legacy traffic | Yes |
| `HaldwaniNainital.unity` | `12.97 MB` | 3.8 km NH-109 route, upgraded to modern `HillDriveCanvas.prefab` | Yes |
| `HillDrive.unity` | `17.88 MB` | Classic Shivalik Foothills warmup climb, upgraded to modern `HillDriveCanvas.prefab` | Yes |

---

## 3. Folder & Asset Footprint (`Assets/`)
- `Assets/_Project/`: `~1,313+ MB`
  - `Models/` (`935.96 MB` — raw FBX/OBJ/GLB sources + `Decimated/` `.asset` meshes)
  - `GeneratedMeshes/` (`290.38 MB` — `Traffic_Fortuner` `119.57 MB`, `Traffic_Alto800` `47.72 MB`, `Traffic_G63` `19.87 MB`, `G63Car`/`JimnyCar` duplicates `103.11 MB`, `Trees` `0.11 MB`)
  - `Scenes/` (`60.01 MB` across 6 `.unity` files)
  - `Terrain/` (`15.04 MB`+), `Textures/` (`7.72 MB`), `Prefabs/` (`2.87 MB`), `Scripts/` (`90+` `.cs` files, `~27,000+` lines), `Audio/` (`1.08 MB`, 15 WAVs), `Fonts/` (`DevanagariFallback.ttf` + `SDF`), `Shaders/` (`HimalayanTriplanarTerrain.shader`, `HimalayanRiverWater.shader`, `MobileRiverWater.shader`), `Tests/` (`EditMode/HillDriveCoreTests.cs`).
- `Assets/Resources/`: `9.21 MB` (`Vehicles/` 13 prefabs, `Prefabs/Showcase/` 13 prefabs, `CarSpecs/` 15 `.asset` ScriptableObjects).
- `Assets/_Recovery/`: `27.65 MB` (unused recovery backup folder).
