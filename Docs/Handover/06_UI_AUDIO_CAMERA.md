# 06 — UI, Input, Audio & Camera Systems

**Status Summary:**
- **Main Menu (`MainMenuController`):** `WORKING` — Fast, mobile-optimized 3D vehicle turntable with LRU preview pool (`0.12 ms` pooled switch), Route Selection Drawer, and Settings Drawer.
- **Driving HUD (`DriveHudController`):** `WORKING` on `UttarakhandRoute.unity` (revamped layout); `PARTIAL` on `HaldwaniNainital.unity` and `HillDrive.unity` (still using older HUD layout).
- **Stage A Setup Panel (`VehicleSetupPanel`):** `WORKING` — Bilingual EN/HI modal when stationary (`SpeedKmh <= 2.0f`) for tyre PSI, snow chains, hill-start assist, wheel chock, and 4WD/HDC.
- **Input (`CarInputProvider`, `TouchSteeringWheel`, `HoldButton`):** `WORKING` — Multi-touch Wheel / Tilt / Arrow Buttons + Editor keyboard controls (`WASD` / Arrows / `Space` / `R` / `C` / `L` / `V`).
- **Audio (`Assets/_Project/Audio/`, `CarEffectsController`, `HimalayanAmbienceController`):** `PLACEHOLDER / WORKING` — Functional 3D/2D audio pipeline, but most `.wav` clips are synthesized/placeholder loops.
- **Camera (`CameraManager`, `ChaseCameraController`, `FixedAnchorCameraRig`):** `WORKING` — Modular `ICarCameraRig` switcher (Chase, Hood, Cockpit/FPV) with touch orbit support (`TouchOrbitZone`).

---

## 1. Main Menu UI (`MainMenuController`)

- **File:** `Assets/_Project/Scripts/UI/MainMenuController.cs` (484 lines)
- **Scene:** `Assets/_Project/Scenes/MainMenu.unity`
- **Features:**
  - **Left-side 3D Turntable:** `previewTurntable` rotates lightweight preview-only prefabs (no `Rigidbody`, `WheelCollider`, or gameplay scripts).
  - **LRU Preview Pool:** `maxPooledPreviews = 4` (`_previewPool` Dictionary + `_lruOrder` List) avoids `Instantiate`/`Destroy` hitches on repeat vehicle switches.
  - **Preloaded Spec Cache:** `PreloadCarSpecs()` loads `CarSpecSO` into `_cachedCarSpecs` once in `Awake()`.
  - **Menu Render Scale:** `mobileMenuRenderScale = 0.80f` applied to URP render scale while in `MainMenu`.
  - **Right-side Vertical Menu:** `Start Expedition`, `Select Route`, `Settings`, `Quit`.
  - **Route Selection Drawer:** `Play Uttarakhand`, `Play Nainital`, `Play Foothills`, displaying best climb times from `PlayerPrefs`.
  - **Settings Drawer:** Steering side toggle (`HillDrive_SteeringSide`: `0 = Right`, `1 = Left`), Quality preset toggle (`HillDrive_QualityPreset`).
  - **Canvas Split:** `MainMenuStaticCanvas` + `MainMenuCanvas` separated to avoid full-canvas layout rebuilds.
  - **Dev-Only Perf Overlay:** `#if DEVELOPMENT_BUILD || UNITY_EDITOR` `PERF: ON/OFF` `OnGUI` toggle showing FPS, last switch `ms`, and GC KB.

---

## 2. Driving HUD & Setup Panel

### 2.1 `DriveHudController`
- **File:** `Assets/_Project/Scripts/UI/DriveHudController.cs` (675 lines)
- **Design:** Zero-GC string/bar updates (caches previous values before setting `.text` / `.fillAmount`).
- **Telemetry Readouts:**
  - Speed (`km/h`), Gear (`R`, `N`, `1`–`6`), RPM bar & text, Fuel bar & text, Progress bar & climb timer (`mm:ss`), Banner alerts, Inclinometer (pitch/roll), Curve Warning (`curveWarningRoot`), Water Wading depth (`waterWadingRoot`), Thermal readout (`thermalReadoutText` + `brakeWarningIcon`).
- **Primary HUD Buttons:** `resetButton`, `cameraButton` (cycles Chase/Hood/FPV), `menuButton` (opens Settings Drawer), `setupButton` (opens `VehicleSetupPanel`).
- **Settings Drawer Controls:** Steer mode (`Wheel` / `Tilt` / `Buttons`), Steer side (`Right` / `Left`), Sensitivity slider, Low-Range `4H`/`4L`, Lights, Weather cycle, Map toggle, Audio mute, Quality preset, Main Menu.
- **Summit Finish Modal:** `summitModalRoot` displays finish summary, `Replay`, and `Next Map`.
- **Scene Parity Issue:**
  - `UttarakhandRoute.unity`: Uses the revamped HUD (`SteeringSideRoot` 415px on right, left pedals, dedicated `R` button, no 4WD/DiffLock UI clutter).
  - `HaldwaniNainital.unity` & `HillDrive.unity`: Still have the older HUD layout (`H-BRAKE`, steering on left).

### 2.2 `VehicleSetupPanel` (Stage A3)
- **File:** `Assets/_Project/Scripts/UI/VehicleSetupPanel.cs` (273 lines)
- **Access Guard:** `OpenPanel()` requires `car.SpeedKmh <= 2.0f`.
- **Controls:** Front/Rear PSI sliders, Snow Chains toggle, Hill-Start Assist toggle, Wheel Chock place/remove, `4WD` mode, `DiffLock`, `HDC`.
- **Localization:** Subscribes to `LocalizationManager.OnLanguageChanged` for live EN/HI switching.

### 2.3 `CliffEdgeHudUI`
- **File:** `Assets/_Project/Scripts/UI/CliffEdgeHudUI.cs` — Displays cliff-edge proximity warning when `RoadHazardZone` detects the vehicle near a drop-off.

---

## 3. Input System (`CarInputProvider`, `TouchSteeringWheel`, `HoldButton`)

- **Files:**
  - `Assets/_Project/Scripts/Input/CarInputProvider.cs` (327 lines)
  - `Assets/_Project/Scripts/UI/TouchSteeringWheel.cs` (99 lines)
  - `Assets/_Project/Scripts/UI/HoldButton.cs`
- **Steering Modes (`SteeringControlMode`):**
  1. `Wheel` (`TouchSteeringWheel`): Multi-touch safe (`_activePointerId`), `maxWheelAngle = 220f`, `returnSpeed = 6f`, `dragSensitivity = 0.80f`, progressive center curve `responseExponent = 1.55f`.
  2. `Tilt` (Accelerometer): `tiltSensitivity = 1.45f`, `tiltDeadzone = 0.06f`.
  3. `Buttons` (Left/Right `HoldButton`): `buttonSteerRate = 4.5f`.
- **Layout Swapping:** `ApplySteeringSideLayout()` reads `HillDrive_SteeringSide` (`0 = Right` default at `(-260, 240)` and pedals at `(260, 240)`; `1 = Left` swaps anchors).
- **Pedal & Utility `HoldButton`s:** `gasButton`, `brakeButton`, `reverseButton`, `handbrakeButton`, `hornButton`.
- **Editor Keyboard Bindings:** Uses Unity's new Input System (`#if ENABLE_INPUT_SYSTEM`): `WASD`/Arrows for drive/steer, `Space` handbrake, `R` reset, `C` camera, `L` lights, `V` horn/other.

---

## 4. Audio Pipeline & Clips

### 4.1 Vehicle Audio (`CarEffectsController`)
- **File:** `Assets/_Project/Scripts/Vehicle/CarEffectsController.cs` (163 lines)
- **AudioSources:** `engineAudio`, `skidAudio`, `dirtAudio`, `hornAudio`, `impactAudio`, `ignitionAudio`.
- **Engine Pitch/Volume:** `minEnginePitch = 0.72f` to `maxEnginePitch = 2.05f`, `minEngineVolume = 0.45f` to `maxEngineVolume = 0.88f`.
- **Ignition:** `TriggerIgnitionOnFirstThrottle()` plays `ignitionClip` once when `ThrottleNormalized > 0.05f`.
- **Horn:** `PlayHorn()` triggers static event `OnPlayerHornHonked` (listened to by `RoadsideLivestock`).
- **Impact SFX:** `OnCollisionEnter()` triggers if `relativeVelocity.magnitude >= 3.5f` (`impactCooldown = 0.35f`, pitch `0.88–1.12`).

### 4.2 Audio Clips Inventory (`Assets/_Project/Audio/`)
All 15 `.wav` clips in `Assets/_Project/Audio/` are functional placeholders/synthesized assets:

| Clip File | Size (Bytes) | Used By | Status |
| :--- | :---: | :--- | :--- |
| `Birds_Himalayan_Loop.wav` | 176,444 | `HimalayanAmbienceController` | `PLACEHOLDER` |
| `Cliff_Edge_Warning_Beep.wav` | 15,480 | `CliffEdgeHudUI` / Hazard | `PLACEHOLDER` |
| `Dirt_Gravel_Placeholder.wav` | 66,194 | `CarEffectsController` (`dirtAudio`) | `PLACEHOLDER` |
| `Engine_Ignition_Start.wav` | 110,294 | `CarEffectsController` (`ignitionClip`) | `PLACEHOLDER` |
| `Engine_Loop_Placeholder.wav` | 88,244 | `CarEffectsController` (`engineAudio`) | `PLACEHOLDER` |
| `Engine_Water_Stall.wav` | 44,144 | `WaterWadingHandler` | `PLACEHOLDER` |
| `Horn_Pahadi.wav` | 28,708 | `CarEffectsController` / AI Traffic | `PLACEHOLDER` |
| `Impact_Thud.wav` | 15,480 | `CarEffectsController` (`impactAudio`) | `PLACEHOLDER` |
| `Livestock_Moo_Bleat.wav` | 39,734 | `RoadsideLivestock` | `PLACEHOLDER` |
| `River_Distant_Rumble.wav` | 132,344 | `HimalayanAmbienceController` / River | `PLACEHOLDER` |
| `Shoulder_Gravel_Loop.wav` | 66,194 | `SurfaceDetector` / Gravel | `PLACEHOLDER` |
| `Tire_Skid_Placeholder.wav` | 66,194 | `CarEffectsController` (`skidAudio`) | `PLACEHOLDER` |
| `Water_Splash.wav` | 52,964 | `WaterWadingHandler` | `PLACEHOLDER` |
| `Water_Wading_Loop.wav` | 88,244 | `WaterWadingHandler` | `PLACEHOLDER` |
| `Wind_Mountain_Loop.wav` | 132,344 | `HimalayanAmbienceController` | `PLACEHOLDER` |

*(Unused starter audio exists in `Assets/SourceFiles/SoundFX/` — e.g., `Music_Ethereal.ogg`, `Music_Exciting.ogg`, `Music_Suspenseful.ogg`, and `TimmyRobot/Sfx/`.)*

---

## 5. Camera System

- **Files:**
  - `Assets/_Project/Scripts/Camera/CameraManager.cs` (87 lines)
  - `Assets/_Project/Scripts/Camera/ChaseCameraController.cs`
  - `Assets/_Project/Scripts/Camera/FixedAnchorCameraRig.cs` (59 lines)
  - `Assets/_Project/Scripts/Camera/TouchOrbitZone.cs`
- **Architecture:**
  - `CameraManager` holds `CameraModeEntry[] modes` (`displayName` + `MonoBehaviour rigBehaviour` implementing `ICarCameraRig`).
  - Disables individual rig `MonoBehaviour`s (`mb.enabled = false`) and ticks only the active `_activeRig.TickCamera(Time.deltaTime)` inside `CameraManager.LateUpdate()`.
  - `CycleCamera()` cycles through Chase -> Hood -> Cockpit/FPV.
- **FixedAnchorCameraRig (Hood & Cockpit/FPV):**
  - Default `localAnchorOffset = (0, 1.48, 0.55)`, `localEulerOffset = (4, 0, 0)`, `baseFov = 65f`, `maxFov = 78f` at `100 km/h`, `positionSmooth = 35f`, `rotationSmooth = 24f`.
  - Paired with `CockpitDashboardAnimator.cs` (`maxVisualSpinDegrees = 180f`, `needleMaxSpeedKmh = 110f` rotating from `115°` to `-115°`) for live interior steering wheel and speedometer needle animation in FPV.
- **Touch Orbit:** `TouchOrbitZone.cs` allows dragging on the screen to orbit the chase camera.
