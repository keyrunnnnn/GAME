# System-by-System Audit Status

Classification legend: **Working correctly** · **Partially working** · **Broken** · **Missing** · **Not tested**

| System | Status | Evidence & Notes |
|---|---|---|
| **Vehicle Controller** | **Partially working** | `CarController.cs` (`1,090` lines) drives all 13 cars, but is a god class with legacy 2H/4H/4L/diff-lock fields while hardcoding 45/55 AWD torque split; engine braking feeds into `wc.brakeTorque`, heating service brakes. |
| **Wheel Colliders & Suspension** | **Working correctly** | All 13 `Resources/Vehicles/*.prefab` have `Rigidbody`, `4` `WheelCollider`s, `CarController`, and `WheelVisualBinder`. |
| **Steering & Handling** | **Partially working** | `CarInputProvider.cs` supports Wheel, Tilt, and Arrow Buttons + sensitivity multiplier; steering feel & high-speed stability on steep slopes need device QA (**Not tested** on device). |
| **Engine, Gearbox & Braking** | **Partially working** | `CarSpecSO` gear ratios, `reverseGearRatio`, and `finalDriveRatio` wired; `VehicleThermalSystem` tuned, but engine-brake torque still heats service brakes. |
| **Camera System** | **Working correctly** | `CameraManager` (`CHASE`, `FPV` across all 4+ maps) persists mode in `PlayerPrefs`. `FixedAnchorCameraRig` uses a single global offset `(0, 1.48, 0.55)` rather than per-car `FpvAnchor`. |
| **Traffic AI** | **Partially working** | 3 generations coexist (`OncomingTrafficCar`, `SingleLaneTrafficManager`/`Car`, `EncounterDirector`/`KinematicTrafficAgent`/`RoadData`). `UttarakhandRoute` & `JoshimathBugyalRoute` have `EncounterDirector`; `DevprayagRoute` is legacy-only; `Haldwani` & `HillDrive` have **0 traffic**. |
| **Road & Terrain Systems** | **Working correctly** | `HimalayanTriplanarTerrain.shader` eliminates cliff stretching; `UttarakhandRoute`, `DevprayagRoute`, `JoshimathBugyalRoute` have sculpted valleys & road splines. |
| **Map Loading & Switching** | **Working correctly** | `MainMenuController` uses `LoadSceneAsync` with progress overlay; `DriveHudController.SwitchMap()` cycles all 5 gameplay maps. |
| **Collision & Physics** | **Working correctly** | `Player <-> Traffic` collision enabled; `SurfaceDetector` sheer-cut zones scoped to `UttarakhandRoute`; `WaterCrossingVolume` wading active. |
| **Main Menu & UI** | **Working correctly** | 5-button right menu (`Start Game`, `Select Map`, `Settings`, `Customize`, `Quit`), `InteractiveTurntable`, `VehicleCustomizeUI`, `SafeAreaFitter`, `HillDriveCanvas.prefab` parity across maps. |
| **Save/Load System** | **Partially working** | `GameSettings.cs` + `VehicleCustomizationStore` (JSON per car) + `VehicleCatalog` ID persistence work, but 12 scripts still call `PlayerPrefs` directly outside `GameSettings`. |
| **Audio System** | **Partially working** | `1.08 MB` total across 15 WAVs (`Engine_Loop_Placeholder.wav` shared by all 13 cars); no `AudioMixer` bus separation. |
| **Lighting & Weather** | **Working correctly** | `HillDrive_URP_Asset` + `HillDriveVolumeProfile` (ACES, Bloom, Vignette) + Procedural Skyboxes + `WeatherAndAtmosphereController` (6 presets) + `CarContactShadow`. |
| **Mobile Input Controls** | **Not tested** | Touch steering wheel, gas/brake/reverse (dimmed when moving), horn, and `InteractiveTurntable` touch/drag implemented in code; requires physical Android device pass. |
| **Performance & Memory** | **Partially working** | `HillDrive_0.9.12_dev.apk` is `235.08 MB` (target `<150 MB`); `0/13` `Showcase_*` prefabs decimated; `GeneratedMeshes` is `290.38 MB`; `UttarakhandRoute` has `5,652` MeshRenderers. |
| **Progression / Economy** | **Broken / Missing** | `RouteProgressManager` computes & saves `1–3` Stars, but no HUD/Menu UI displays Stars; no currency, missions, or vehicle unlock progression. |
| **Crash Reporting & Analytics** | **Missing** | Local `CrashAndPerfWatchdog.cs` exists, but no Firebase Crashlytics / Analytics SDK or Unity Cloud Diagnostics is integrated. |
