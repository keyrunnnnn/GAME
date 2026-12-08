# 06 — UI, Input, Audio & Camera Systems

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) — `AUD-003` placeholder audio remains open.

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
- **Progression & Missions HUD (`ProgressionHudBar`):** Top-left pill displaying `LVL X • COINS • MISSIONS C/T`; tapping opens collapsible `MissionsPopup`. Vehicle tagline displays `OWNED` or `LOCKED (N COINS)`.
- **Vehicle Customization (`VehicleCustomizeUI` + `CarCustomizationApplier`):** 9 categories (`COLOR`, `WHEELS`, `TIRES`, `LIGHTS`, `GRILLE`, `FENDER`, `TINT`, `PLATE`, `REAR TXT`) — fixed rotation-independent plate bounds (`MeshFilter`), raised/enlarged rear window text (`1.45x0.45`, `fontSizeMax=2.4`), URP Transparent `ApplyGlassTint()`, `_fenderTargets`, and expanded grille matching.
- **3D Interactive Turntable:** Preserved (`InteractiveTurntable` + 4-slot LRU preview pool).

---

## 2. Driving HUD & Mobile Input (`DriveHudController`, `CarInputProvider`)
- **All 5 Maps Touch & Quality Wired:** `CarInputProvider` (all 7 touch controls + steering/pedal roots) and `DriveHudController` (`inputProvider`, `qualityButton`) are now 100% wired across **all 5/5 gameplay maps** (`inpMissing=[]`, `hudMissing=[]`).
- **Pro Driving Aids:** Auto-attached `MountainMiniMapUI` (heading-up `180 m` road/bay/traffic radar), `ReverseAssistUI` (rear proximity bar while reversing), and Checkpoint PB split deltas (`±X.Xs PB`).
- **Steering Sensitivity (`CarInputProvider.cs`):** Speed-dependent steering damping (`1.0x` at `<=25 km/h` → `0.68x` at `100 km/h`) + smooth rate-limited `MoveTowards` (`10–16` scaled by `HillDrive_SteerSens` `0.5–1.8`), preserving max steer angle and keyboard/controller input.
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
