# 09 — Known Issues, Tech Debt & Recommended Roadmap

---

### Resolved Since Initial Audit (`0.9.3_dev` – `0.9.4_dev`, Dec 1, 2026)
- **Resolved (`CarSpecSO` in APK):** All 15 `CarSpec_*.asset` files moved to `Assets/Resources/CarSpecs/` with `CarSpecValidator` (`15/15 OK`).
- **Resolved (Grip Overwrite Conflict):** Unified per-wheel `GripSource` matrix in `CarController` (`Surface`, `Tyre`, `Hazard`, `Weather`, `Damage`).
- **Resolved (`QualityPreset` Key Mismatch):** `GameSettings` unified on `HillDrive_QualityPreset`.
- **Resolved (`creta_hp.fbx` / Unused Packages / Dead Resources):** Cleared `Traffic_Creta` from `UttarakhandRoute`, quarantined dead `Scorpio`/`Defender` prefabs, removed `cinemachine`, `recorder`, `iet-framework`, compressed textures/cubemaps (`ASTC_6x6`) & audio (`Vorbis`), and batched static meshes on `Jimny`/`G63`/`Traffic_*` (`8,944 -> 3,900` renderers).
- **Resolved (APK Vehicle & Gameplay Bugs in `0.9.4_dev`):**
  - `WheelVisualBinder`: Fixed empty `WheelPivot_*` prefabs (`HasValidWheelChildren` self-heal + `lc.y < 0.85f` steering-wheel filter) so **13/13** vehicles spin/steer wheels at runtime.
  - `AltoCar` / `Showcase_AltoCar`: Rotated `VisualModel` `(0, 180, 0)` to face `+Z`.
  - `Showcase_TharCar`: Assigned `Mat_TharBody` + `CarCustomizationApplier` so Thar is no longer black on the home screen.
  - `CarInputProvider`: `R` button slows forward motion (`> 2.5 km/h`) and engages Reverse + throttle cleanly.
  - `LayerSetupUtility`: Enabled `Player (8)` ↔ `Traffic (9)` collision (`IgnoreLayerCollision(8, 9, false)`).
  - `CarEffectsController`: Muted `skidAudio` (`peee`) and `dirtAudio` (`shhh` hiss) while braking (`BrakeNormalized > 0.05f`).
  - `UttarakhandRoute`: Removed `Uttarakhand_Landmarks` / `RoadArchway` boards and placed `22` Indian IRC road signs (`IndianRoadSigns.png`).

---

## 1. Known Issues (Remaining — Ranked by Priority)

### P0 — Critical / Gameplay-Blocking
1. **AI Traffic Mid-Transition (Legacy Broken, New R3–R5 Pending):**
   - `UttarakhandRoute.unity` still uses legacy `SingleLaneTrafficManager` / `SingleLaneTrafficCar`; R1 (`RoadData.cs`, 57 bays) and R2 (`KinematicTrafficAgent.cs`) are built, while **R3–R5** (detection, braking, honk, yield negotiation, reversing/tucking, `EncounterDirector`) remain **PENDING**.

### P1 — Major / Functional Divergence
2. **Secondary Map HUD Divergence (`HaldwaniNainital.unity` & `HillDrive.unity`):**
   - `UttarakhandRoute.unity` (and `DevprayagRoute.unity`) have the revamped HUD (`SteeringSideRoot` right, left pedals, dedicated `R` button), whereas `HaldwaniNainital.unity` and `HillDrive.unity` still use the older HUD layout.
3. **Legacy Yield Policy Variants Unimplemented (`IYieldDecisionPolicy.cs`):**
   - `YieldRuleType.UphillYieldsToDownhill` and `YieldRuleType.SmallerYieldsToLarger` exist in the enum, but `YieldPolicyFactory.CreatePolicy()` falls through to `AiAlwaysYieldsPolicy`.

### P2 — Minor / Polish & Footprint
4. **Remaining Heavy Vehicle Meshes (`209.1 mb` Mesh in Build Report):**
   - `fortuner_2021.fbx` (`18.8 mb`), `scorpio_n.fbx` (`18.8 mb`), `Suzuki_Gypsy_2016.obj` (`14.8 mb`), `hilux.fbx` (`12.9 mb`), `safari.fbx` (`11.9 mb`), and `Maruti 800 AC.fbx` (`8.5 mb`) still account for most of the `231.4 MB` APK — mesh decimation in Blender/DCC is needed to reach `< 150 MB`.
5. **Placeholder Audio & Procedural Fallback Meshes:**
   - Engine/horn/impact `.wav` clips in `Assets/_Project/Audio/` are still placeholders (Phase 5 Stage D).

---

## 2. Tech Debt Audit

### 2.1 Runtime `FindAnyObjectByType` Audit
Observed runtime calls in `Assets/_Project/Scripts/` (excluding `Editor/`):
- **Gameplay / Traffic:** `SingleLaneTrafficManager.cs` (lines 82–84), `SingleLaneTrafficCar.cs` (lines 212, 227), `PassingBayRegistry.cs` (lines 47–48), `OncomingTrafficCar.cs` (lines 35–36), `PlayerVehicleSpawner.cs` (lines 79, 82, 85, 88, 91, 126, 129, 132), `RouteProgressManager.cs` (lines 61–62).
- **Vehicle:** `SurfaceDetector.cs` (lines 133–135), `TyreAndSurfaceSystem.cs` (line 69).
- **Environment:** `HimalayanAmbienceController.cs` (lines 113, 115), `RoadsideLivestock.cs` (line 145), `WeatherAndAtmosphereController.cs` (lines 72, 79–80).
- **UI:** `CliffEdgeHudUI.cs` (line 32), `DebugPanel.cs` (lines 41, 46), `DriveHudController.cs` (lines 176, 239), `VehicleSetupPanel.cs` (line 56).

### 2.2 Hardcoded Values & Legacy Coupling
- `SingleLaneTrafficCar` hardcodes `passingBayTuckOffset = 1.45f` and `5.5s` wait timeout instead of reading `PassingBay` geometry from `RoadData`.
- `CarController` hardcodes 6-speed gear ratios `{4.15, 2.75, 1.85, 1.35, 1.00, 0.78}` and `finalDriveRatio = 3.85` rather than reading per-vehicle drivetrains from `CarSpecSO`.
- `VehicleCatalog.Vehicles[]` duplicates torque/speed/mass data alongside `CarSpecSO`.

---

## 3. WHAT I RECOMMEND NEXT (Top 10 Prioritized Tasks)

| Priority | Task | Effort | Key Risk / Dependency |
| :---: | :--- | :---: | :--- |
| **1** | **Complete AI Traffic Phases R3–R5** (`KinematicTrafficAgent` detection, braking, honk, yield negotiation, bay reverse/tuck + `EncounterDirector`, then disable `SingleLaneTrafficManager`). | **L** | Must preserve `0.000m` spline accuracy on hairpins and prevent deadlocks with player. |
| **2** | **Move `CarSpec_*.asset` to `Assets/Resources/CarSpecs/` & author missing 9 `CarSpecSO` assets** so `VehicleCatalog.LoadCarSpec()` works in Android APKs for all 15 vehicles. | **S** | Low risk; verify `CarController` + Stage A systems pick up non-null `CarSpecSO` on device. |
| **3** | **Unify `SurfaceDetector` & `TyreAndSurfaceSystem` grip multipliers** into a single multiplicative pipeline (e.g., `baseSurfaceGrip * tyreModifier`) instead of two `SetSurfaceGripMultiplier()` calls. | **S** | Needs quick drive test on mud/gravel/snow to confirm climb traction balance. |
| **4** | **Unify `QualityPresetController` & `MainMenuController` pref key** (`HillDrive_QualityPreset` vs `HillDrive_MobileQualityPreset`). | **S** | Zero risk; immediate fix for quality setting persistence. |
| **5** | **Sync revamped HUD prefab/layout to `HaldwaniNainital.unity` & `HillDrive.unity`** so all 3 driving maps match `UttarakhandRoute.unity`. | **M** | Check `CarInputProvider` & `DriveHudController` scene serialized references. |
| **6** | **Decimate/LOD oversized vehicle FBX meshes** (especially `creta_hp.fbx` at `86.5 mb`) to shrink APK from `~278 MB` under `150 MB` and cut mobile RAM. | **M** | Verify wheel pivots and `BoxCollider` clearance (`minY = +0.42m`) remain intact. |
| **7** | **Configure `DynamicsManager.asset` Layer Collision Matrix** to stop unnecessary layer-vs-layer broadphase checks. | **S** | Verify `WheelCollider`s, `RoadHazardZone`, and `WaterCrossingVolume` triggers still fire. |
| **8** | **Replace placeholder `.wav` audio clips** with authentic diesel/petrol engine loops, pahadi horn, and compressed Vorbis/ADPCM import settings. | **M** | Audio balancing across `CarEffectsController` & `HimalayanAmbienceController`. |
| **9** | **Eliminate runtime `FindAnyObjectByType` calls** via explicit inspector wiring or `PlayerVehicleSpawner` dependency injection. | **M** | Reduces scene load hiccups and null-ref surprises. |
| **10** | **Remove unused `Cinemachine` & `Recorder` packages** from `Packages/manifest.json` after confirming zero references. | **S** | Check Editor scripts for any incidental imports before removing. |
