# 10 — Assets, Placeholders & Test/Debug Guide

---

## 1. Packages & Third-Party Dependencies

Observed from `Packages/manifest.json`:

| Package | Version | Usage Status |
| :--- | :---: | :--- |
| `com.unity.render-pipelines.universal` (URP) | `17.6.0` | `WORKING` — Active render pipeline |
| `com.unity.inputsystem` | `1.20.1` | `WORKING` — Editor keyboard & mobile touch/accel input |
| `com.unity.splines` | `2.9.2` | `WORKING` — Mountain road splines (`UttarakhandRoute`, `RoadData`, `SingleLaneTrafficCar`) |
| `com.unity.ugui` | `2.6.0` | `WORKING` — Main Menu & Driving HUD |
| `com.unity.cinemachine` | `6.6.0` | `PLACEHOLDER / UNUSED` — Installed, replaced by custom `CameraManager` / `ChaseCameraController` |
| `com.unity.recorder` | `5.1.8` | `PLACEHOLDER / UNUSED` — Installed, not used by runtime |

---

## 2. Vehicle Prefabs & Models

### 2.1 Playable Gameplay Prefabs (`Assets/Resources/Vehicles/`)
All **15** playable prefabs exist and match `VehicleCatalog.Vehicles[]`:
- `AltoCar.prefab`, `BoleroCar.prefab`, `DefenderCar.prefab`, `DusterCar.prefab`, `FortunerCar.prefab`, `G63Car.prefab`, `GypsyCar.prefab`, `HiluxCar.prefab`, `JimnyCar.prefab`, `RaptorCar.prefab`, `SafariCar.prefab`, `ScorpioCar.prefab`, `ScorpioNCar.prefab`, `TharCar.prefab`, `WranglerCar.prefab`.

### 2.2 Menu Showcase Preview Prefabs (`Assets/Resources/Prefabs/Showcase/`)
All **15** lightweight preview-only prefabs (`Showcase_<Id>.prefab`) exist and are pooled by `MainMenuController`.

### 2.3 Oversized / Unoptimized Source Meshes
- `creta_hp.fbx` (`86.5 mb` in `ContentSizeSummary.txt`) is the largest single asset in the build; `Mesh` total is `343.0 mb` of `482.2 mb`.

---

## 3. Procedural & Placeholder Assets (Exact Plug-In Slots)

| Category | Current Asset / Implementation | Status | Plug-In Slot for Production Replacement |
| :--- | :--- | :---: | :--- |
| **Engine / Tyre / Ambient Audio** | 15 `.wav` clips in `Assets/_Project/Audio/` (`Engine_Loop_Placeholder.wav`, `Tire_Skid_Placeholder.wav`, `Dirt_Gravel_Placeholder.wav`, `Horn_Pahadi.wav`, etc.) | `PLACEHOLDER` | Replace `.wav` files in `Assets/_Project/Audio/` or assign on `CarEffectsController` / `HimalayanAmbienceController` / `WaterWadingHandler` / `RoadsideLivestock` |
| **Unused Starter Audio** | `Assets/SourceFiles/SoundFX/` (`Music_Ethereal.ogg`, `Music_Exciting.ogg`, `Music_Suspenseful.ogg`, `TimmyRobot/Sfx/`) | `UNUSED` | Safe to remove or wire to `MainMenuController` BGM |
| **Wheel Chock & Snow Chains** | Procedural/runtime visual geometry created by `HillStartAndChockSystem` / `TyreAndSurfaceSystem` | `PLACEHOLDER` | Assign dedicated prefabs on `HillStartAndChockSystem` / `TyreAndSurfaceSystem` |
| **Menu Shadow** | `MenuBlobShadow` quad under `previewTurntable` in `MainMenu.unity` | `PLACEHOLDER / INTENTIONAL` | Kept intentionally for 60 FPS mobile menu performance |
| **Roadside Livestock** | Procedural node animation (`headTransform`, `bodyTransform`, `legTransforms`) on `RoadsideLivestock` | `PLACEHOLDER` | Replace with rigged/animated cow & goat prefabs keeping `RoadsideLivestock` component |
| **`CarSpecSO` Data** | Only 6 `.asset` files in `Assets/_Project/Data/CarSpecs/` (`Alto`, `Bolero`, `Duster`, `G63`, `Thar`, `Wrangler`) | `PARTIAL` | Move to `Assets/Resources/CarSpecs/` and create remaining 9 `CarSpecSO` assets |

---

## 4. Test & Debug Guide (`DebugPanel.cs` & Editor Tools)

### 4.1 Runtime Debug Panel (`Assets/_Project/Scripts/UI/DebugPanel.cs`)
On-screen `OnGUI` debug cheats (lines 119–191) for QA & device testing:
- **Thermal:** `Heat Brakes (+120C)`, `Heat Engine (+30C)`, `Cool Down All`
- **Recovery / Grip:** `Place/Remove Chock`, `Toggle Hill-Start`, `Equip/Remove Snow Chains`
- **Tyre Pressure:** `Low PSI (20)`, `Std PSI (32)`, `High PSI (38)`
- **Environment / Localization:** `Toggle Language (EN/HI)`, `Refuel 100%`, `Cycle Weather`
- **Events:** `Test Puncture Event`, `Test Breakdown Event`

### 4.2 Main Menu Dev Perf Overlay (`MainMenuController.cs`)
- Wrapped in `#if DEVELOPMENT_BUILD || UNITY_EDITOR`: on-screen `PERF: ON/OFF` toggle displays live `FPS`, last vehicle switch `ms`, and switch GC `KB`.

### 4.3 Keyboard Shortcuts in Editor (`CarInputProvider.cs`)
- `WASD` / Arrow Keys: Throttle, Brake/Reverse, Steer
- `Space`: Handbrake | `R`: Reset car | `C`: Cycle camera | `L`: Toggle lights | `V`: Horn

### 4.4 Editor Menu Generators (`Assets/_Project/Scripts/Editor/`)
- `AndroidMobileOptimizer.cs` (`HillDrive/5. Apply Android Mobile Optimizations`)
- `MenuOptimizationUtility.cs`, `MainMenuBuilder.cs`, `UttarakhandRouteGenerator.cs`, `HaldwaniNainitalGenerator.cs`, `StageASceneSetup.cs`, `CarSpecFactory.cs`, `VehicleCatalogBuilder.cs`, `TrafficPrefabsBuilder.cs`, `SetupSceneTraffic.cs`.
