# 02. World, Maps, UI, Audio & Camera

**Last Updated:** 2026-12-08 (fix/autopilot-all-v2 + LODGroup Retrofit, APK 191.27 MB @ 19:30:14)

---

# 04. World & Maps

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) â€” Environment prop `LODGroup`s added (`HillDrive`: `1,861`, `HaldwaniNainital`: `1,399`, `DevprayagRoute`: `225`, `UttarakhandRoute`: `0`).

## 1. All 5 Gameplay Maps (Verified in `EditorBuildSettings`)
All 5 routes have `0` missing scripts, `0` broken materials (`Weather_RainVFX` & `Weather_SnowVFX` fixed with URP transparent particle materials), `0` `playOnAwake` audio leaks, `CarInputProvider` present, `10/10` grounded road spline raycasts, and `EncounterDirector` wired to its dedicated `MapTrafficConfigSO` + `Traffic_*.prefab` pool:

| Map Scene | Spline Length | Knots | Terrain Size | MeshRenderers / LODGroups | Traffic Config & Prefabs | Special Features & Status |
| :--- | :---: | :---: | :--- | :---: | :--- | :--- |
| **`UttarakhandRoute.unity`** (Primary) | **`7,408 m`** (`7.41 km`) | `85` | `2400 x 650 x 2400` | `5,751` / `0` | `TrafficConfig_Uttarakhand` (`12` prefabs, `38` bays) | 3-ridge Alaknanda gorge, river crossing, 3 hazards, 3 fuel pickups, Indian IRC signs, legacy traffic disabled. **Live PlayMode Verified (`0` errors, `0` warnings).** Full drive `NOT TESTED`. |
| **`JoshimathBugyalRoute.unity`** (New) | **`3,655 m`** (`3.66 km`) | `26` | `2000 x 520 x 2000` | `590` / `1` | `TrafficConfig_JoshimathBugyal` (`19` prefabs, `19` bays) | High-altitude meadows, tea gardens, river ford, 3 fuel pickups. **`CarInputController` (`MAP-001`) fixed.** **Live PlayMode Verified (`0` errors, `0` warnings, `4` active traffic agents).** Full drive `NOT TESTED`. |
| **`DevprayagRoute.unity`** | **`2,233 m`** (`2.23 km`) | `23` | `1800 x 380 x 1800` | `1,120` / `0` | `TrafficConfig_Devprayag` (`19` prefabs) | Sculpted `35â€“55Â°` valley, steel truss bridge, hairpin convex mirror, 2 fuel pickups, legacy traffic disabled. Static verified; full drive `NOT TESTED`. |
| **`HaldwaniNainital.unity`** | **`2,554 m`** (`2.55 km`) | `17` | `2400 x 620 x 2400` | `3,441` / `0` | `TrafficConfig_HaldwaniNainital` (`19` prefabs) | Jeolikote forest climb, tight hairpins, Naini Lake, 3 hazards, 3 fuel pickups. Static verified; full drive `NOT TESTED`. |
| **`HillDrive.unity`** | **`4,635 m`** (`4.64 km`) | `28` | `2000 x 600 x 2000` | `4,826` / `0` | `TrafficConfig_HillDrive` (`19` prefabs) | Foothills mountain ascent, cliff drops, 3 hazards, 3 fuel pickups. Static verified; full drive `NOT TESTED`. |

## 2. World & Environment Highlights
- **Road Connectivity & Grounding:** Sampled 10 points along every map's `SplineContainer` (`0%` to `100%`) with downward physics raycasts â€” **10/10 grounded (`bad=0`) on all 5 maps**.
- **Weather VFX Fixed (`VIS-002`):** Shared transparent URP materials (`Assets/_Project/Materials/Mat_Weather_Rain.mat` and `Mat_Weather_Snow.mat`) assigned to `Weather_RainVFX` & `Weather_SnowVFX` across `UttarakhandRoute`, `DevprayagRoute`, `HaldwaniNainital`, and `HillDrive`.
- **River Water Shader Fix:** `RiverWaterFlowAnimator.cs` now checks `_FlowSpeed` property type (`Vector` vs `Float`), eliminating the `Property _FlowSpeed already exists with a different type: 2` runtime error on `UttarakhandRoute`.
- **Auxiliary Light Shadows:** Disabled shadow casting on non-directional auxiliary lights across all 5 gameplay scenes to reduce mobile GPU overhead.

## 3. Remaining Map Risks & Pending Verification
- **Full Start-to-Finish Driving Traversal (`NOT TESTED`):** No map has yet undergone a complete manual start-to-finish drive from spawn to summit trigger.
- **Scene LODGroups (`PERF-002`):** `UttarakhandRoute` (`5,751` MRs), `HillDrive` (`4,826` MRs), `HaldwaniNainital` (`3,441` MRs), and `DevprayagRoute` (`1,120` MRs) still have `0` `LODGroup`s on roadside props.
- **Tree Shader Warnings (Editor):** Terrain tree prefabs (`DeodarPine_Terrain`, `BuranshTree_Terrain`, `WildCliffPlant_Card`, `CliffRockOutcrop_Terrain`) log Unity Terrain shader advisories in Editor when terrain initializes.

---

# 06 â€” UI, Input, Audio & Camera Systems

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) â€” `AUD-003` placeholder audio remains open.

---

## 1. Main Menu UI (`MainMenuController` & `MainMenu.unity`)
- **Right-Side Vertical Menu (`FloatingMenuPanel`):** Fixed overlaps with `VerticalLayoutGroup` (`spacing=16`, right-anchored `450x520`) in exact order:
  1. `StartExpeditionBtn` (`410x96`)
  2. `SelectRouteBtn` (`410x78`)
  3. `CustomizeBtn` (`410x78`)
  4. `SettingsBtn` (`410x78`)
  5. `QuitBtn` (`410x72`)
- **Full-Screen Route Selection Page (`RouteSelectionDrawer`):** Dedicated opaque dark-alpine full-screen page with top header bar, top-left **`< BACK`** button, and **5 route banner cards** (`UTTARAKHAND`, `HALDWANI - NAINITAL`, `FOOTHILLS ASCENT`, `DEVPRAYAG ROUTE`, `JOSHIMATH BUGYAL`), each with distinct accent colors, descriptions, best times, and interactive `DRIVE >` buttons.
- **Full-Screen Settings Page (`SetPanel`):** Opaque dark-alpine page with Steering Side, Quality Preset (`Low/Balanced/High`), and `ONCOMING TRAFFIC: ON / OFF` (Y-spacing adjusted to prevent overlap).
- **Progression & Missions HUD (`ProgressionHudBar`):** Top-left pill displaying `LVL X â€¢ COINS â€¢ MISSIONS C/T`; tapping opens collapsible `MissionsPopup`. Vehicle tagline displays `OWNED` or `LOCKED (N COINS)`.
- **Vehicle Customization (`VehicleCustomizeUI` + `CarCustomizationApplier`):** 9 categories (`COLOR`, `WHEELS`, `TIRES`, `LIGHTS`, `GRILLE`, `FENDER`, `TINT`, `PLATE`, `REAR TXT`) â€” fixed rotation-independent plate bounds (`MeshFilter`), raised/enlarged rear window text (`1.45x0.45`, `fontSizeMax=2.4`), URP Transparent `ApplyGlassTint()`, `_fenderTargets`, and expanded grille matching.
- **3D Interactive Turntable:** Preserved (`InteractiveTurntable` + 4-slot LRU preview pool).

---

## 2. Driving HUD & Mobile Input (`DriveHudController`, `CarInputProvider`)
- **All 5 Maps Touch & Quality Wired:** `CarInputProvider` (all 7 touch controls + steering/pedal roots) and `DriveHudController` (`inputProvider`, `qualityButton`) are now 100% wired across **all 5/5 gameplay maps** (`inpMissing=[]`, `hudMissing=[]`).
- **Pro Driving Aids:** Auto-attached `MountainMiniMapUI` (heading-up `180 m` road/bay/traffic radar), `ReverseAssistUI` (rear proximity bar while reversing), and Checkpoint PB split deltas (`Â±X.Xs PB`).
- **Steering Sensitivity (`CarInputProvider.cs`):** Speed-dependent steering damping (`1.0x` at `<=25 km/h` â†’ `0.68x` at `100 km/h`) + smooth rate-limited `MoveTowards` (`10â€“16` scaled by `HillDrive_SteerSens` `0.5â€“1.8`), preserving max steer angle and keyboard/controller input.
- **Horn Button Placement (`PositionHornOppositeSteering`):** Synced inside `ApplySteeringSideLayout()` so `HornButton` is always anchored on the opposite side of the steering control (including when steering side is toggled mid-game).
- **Reverse Control:** `ReverseButtonHeld` prevents first-frame reverse cancellation in `CarController`; cleanly clears `IsReversing` on release/gas transition.
- **In-Game Settings Drawer (`DriveHudController`):** Includes `TRAFFIC: ONCOMING ON / OFF` toggle, Summit modal showing `+Coins / +XP / LVL`, and live Mission Completion banner notifications.

---

## 3. Audio Pipeline (`AudioManager`, `VehicleAudioController`, `CarEffectsController`)
- **Single Engine Loop Verified (`AUD-001` Fixed):** `CarEffectsController.UpdateEngineAudio()` yields engine playback exclusively to `VehicleAudioController` when present (`PlayingCarAudioCount = 1` verified in PlayMode).
- **Smooth Automatic Gear Transitions (`AUD-003` Fixed):** Removed harsh `Impact_Thud` `gearShiftClip` from all 13 `AudioConfig_*.asset` files (`AllAudioConfigs_DoNotUseImpactThudForGearShift` PASS); `VehicleAudioController` applies smooth RPM pitch-dip transitions (`-0.10f` upshift, `+0.08f` downshift, `0.55f` cooldown).
- **Zero Unwanted Startup Audio (`AUD-002` & `AUD-004` Fixed):** `playOnAwake = false` enforced on all 6 scenes, all 13 vehicle prefabs (`AllVehiclePrefabs_HaveNoPlayOnAwakeAudioSources` PASS), and all 19 traffic prefabs; `PlayerVehicleSpawner` deactivates baked `existingCar` before `Destroy()`; `2.0s` startup collision audio guard prevents spawn-drop impact SFX.
- **AudioListeners:** Exactly `1` `AudioListener` (`Main Camera`) verified in all 6 scenes.
- **4-Class Distinct Engine Audio + UI SFX:** Synthesized and assigned 4 seamless engine loop classes (`Engine_Petrol_Small`, `Engine_Diesel_SUV`, `Engine_Pickup_Turbo`, `Engine_V8_Offroad`) across all 13 `AudioConfig_*.asset` files (`AllAudioConfigs_UseMultipleDistinctEngineClasses` PASS; live PlayMode verified `Engine_Petrol_Small` on `GypsyCar`), plus `Resources/Audio/UI_Click.wav` & `UI_Unlock.wav`.

---

## 4. Camera System (`CameraManager`, `ChaseCameraController`, `FixedAnchorCameraRig`)
- **Per-Vehicle RHD FPV Calibration (`CAM-001`):** `CarSpecSO` stores `fpvCameraLocalOffset`, `fpvCameraLocalEuler`, and `cockpitFov = 68f` calibrated across all 13 vehicles using rotation-independent local `MeshFilter` bounds (Indian RHD right-side driver seat, e.g., `(0.26, 1.62, 0.59)` on `GypsyCar`).
- **Near Clip Plane:** `FixedAnchorCameraRig.Awake()` sets `_cam.nearClipPlane = 0.08f` to minimize dashboard/windshield clipping.
- **Remaining Camera Verification:** Live visual cabin/windscreen inspection across all 13 interiors remains `NOT TESTED`.

