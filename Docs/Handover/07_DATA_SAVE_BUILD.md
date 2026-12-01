# 07 — Data, Save System & Build Pipeline

**Status Summary:**
- **Vehicle Catalog (`VehicleCatalog`):** `WORKING` — 15 playable vehicles (`Vehicles[]` static array) with `ResourcePath` and `ShowcasePath`.
- **`CarSpecSO` Loading (`VehicleCatalog.LoadCarSpec`):** `WORKING` — All 15 `CarSpec_*.asset` files reside in `Assets/Resources/CarSpecs/`, loaded via `Resources.Load<CarSpecSO>()` + static cache, and validated pre-build by `CarSpecValidator` (`15/15`).
- **Save System (`PlayerPrefs`):** `WORKING` — 17 `HillDrive_*` keys persisted locally.
- **Android Build Pipeline:** `WORKING` — Unity `6000.6.11f1`, IL2CPP / ARM64 (`AndroidTargetArchitectures: 2`), Min SDK `26`, latest Dev APK: `Builds/Android/HillDrive_0.9.4_dev.apk` (`242,683,669` bytes / `231.4 MB`).

---

## 1. Vehicle Data & ScriptableObjects

### 1.1 `VehicleCatalog` (`Assets/_Project/Scripts/Vehicle/VehicleCatalog.cs`)
- Static catalog of **15 playable vehicles** (`Vehicles[]`), each defining `Id`, `DisplayName`, `Tagline`, `ResourcePath` (`Vehicles/<Id>`), `ShowcasePath` (`Prefabs/Showcase/Showcase_<Id>`), `MaxMotorTorque`, `MaxSpeedKmh`, `MassKg`, and `DefaultAllWheelDrive`.
- Examples observed: `TharCar` (2400 Nm, 1750 kg), `BoleroCar` (2750 Nm, 1880 kg), `ScorpioCar` (2550 Nm, 1820 kg), `ScorpioNCar` (2800 Nm, 1880 kg), `WranglerCar` (2650 Nm, 1820 kg), `DefenderCar` (3100 Nm, 2100 kg), `G63Car` (3250 Nm, 2350 kg), `AltoCar` (1250 Nm, 780 kg, FWD/2WD default).

### 1.2 `CarSpecSO` Assets (`Assets/Resources/CarSpecs/`)
- All **15** `CarSpecSO` `.asset` files now exist in `Assets/Resources/CarSpecs/` (`CarSpec_Alto`, `CarSpec_Bolero`, `CarSpec_Defender`, `CarSpec_Duster`, `CarSpec_Fortuner`, `CarSpec_G63`, `CarSpec_Gypsy`, `CarSpec_Hilux`, `CarSpec_Jimny`, `CarSpec_Raptor`, `CarSpec_Safari`, `CarSpec_Scorpio`, `CarSpec_ScorpioN`, `CarSpec_Thar`, `CarSpec_Wrangler`).
- `VehicleCatalog.LoadCarSpec(carId)` uses `Resources.Load<CarSpecSO>($"CarSpecs/CarSpec_{shortId}")` with a static `Dictionary<string, CarSpecSO>` cache and logs `[HD/Spec] MISSING <id>, using defaults` if missing. `CarSpecValidator` validates `15/15` specs on `HillDrive/Validate/CarSpecs` and blocks invalid builds via `IPreprocessBuildWithReport`.

---

## 2. Save System (`PlayerPrefs`)

All persistence uses Unity `PlayerPrefs` (no JSON/binary save file or cloud sync):

| Key | Type | Purpose / Owner |
| :--- | :---: | :--- |
| `HillDrive_VehicleIndex` | `int` | Selected vehicle index in `VehicleCatalog` |
| `HillDrive_SteeringSide` | `int` | `0 = Right` (default), `1 = Left` (`MainMenuController` / `CarInputProvider`) |
| `HillDrive_SteeringControlMode` | `int` | `0 = Wheel`, `1 = Tilt`, `2 = Buttons` (`CarInputProvider`) |
| `HillDrive_UseTiltSteer` | `int` | Legacy tilt toggle (`CarInputProvider`) |
| `HillDrive_SteerSens` | `float` | Steering sensitivity multiplier (`CarInputProvider` / `DriveHudController`) |
| `HillDrive_QualityPreset` | `int` | Graphics quality preset index (`QualityPresetController` / `MainMenuController`) |
| `HillDrive_BestClimbSeconds_UttarakhandRoute` | `float` | Best summit time for `UttarakhandRoute` |
| `HillDrive_BestClimbSeconds_HaldwaniNainital` | `float` | Best summit time for `HaldwaniNainital` |
| `HillDrive_BestClimbSeconds_HillDrive` | `float` | Best summit time for `HillDrive` |
| `HillDrive_BestClimbSeconds` | `float` | Legacy fallback best climb time |
| `HillDrive_Language` | `int` | `0 = English`, `1 = Hindi` (`LocalizationManager`) |
| `HillDrive_HillStartAssist` | `int` | Hill-Start Assist enabled (`HillStartAndChockSystem`) |
| `HillDrive_TyrePsiFront` | `float` | Front tyre PSI (`TyreAndSurfaceSystem` / `VehicleSetupPanel`) |
| `HillDrive_TyrePsiRear` | `float` | Rear tyre PSI (`TyreAndSurfaceSystem` / `VehicleSetupPanel`) |
| `HillDrive_ChainsEquipped` | `int` | Snow chains equipped (`TyreAndSurfaceSystem`) |
| `HillDrive_PaintIndex` | `int` | Selected vehicle paint index (`CarCustomizationApplier`) |
| `HillDrive_DriveIndex` | `int` | Selected drivetrain/customization index (`CarCustomizationApplier`) |

---

## 3. Build Settings & Android Player Configuration

Observed from `ProjectSettings/ProjectVersion.txt`, `ProjectSettings/EditorBuildSettings.asset`, and `ProjectSettings/ProjectSettings.asset`:

- **Unity Version:** `6000.6.11f1 (34837772f4f8)`
- **Company / Product:** `Digitastic` / `HillDrive`
- **Version:** `bundleVersion: 4.0.1`, `AndroidBundleVersionCode: 1`
- **Color Space:** Linear (`m_ActiveColorSpace: 1`)
- **Orientation:** Auto-Rotation Landscape (`defaultScreenOrientation: 4`)
- **Android Min SDK:** API `26` (`AndroidMinSdkVersion: 26`)
- **Android Target SDK:** `0` (Automatic / highest installed)
- **Android Architecture:** ARM64 (`AndroidTargetArchitectures: 2`)
- **Enabled Build Scenes (5):**
  - `0`: `Assets/_Project/Scenes/MainMenu.unity`
  - `1`: `Assets/_Project/Scenes/UttarakhandRoute.unity`
  - `2`: `Assets/_Project/Scenes/HaldwaniNainital.unity`
  - `3`: `Assets/_Project/Scenes/HillDrive.unity`
  - `4`: `Assets/_Project/Scenes/DevprayagRoute.unity`

---

## 4. Build Size & Asset Breakdown

Observed from `Builds/Android/` and Unity Editor Build Reports:

- **Latest Dev APK:** `Builds/Android/HillDrive_0.9.4_dev.apk` — **`242,683,669` bytes (`231.4 MB`)** *(includes new `DevprayagRoute.unity`, generated environment textures, and all 7 APK fixes)*.
- **Optimization Milestone (`0.9.3_dev` vs `HillDrive_Uttarakhand.apk`):**
  - `HillDrive_Uttarakhand.apk`: `291,857,470` bytes (`278.3 MB`) → `HillDrive_0.9.3_dev.apk`: `238,044,847` bytes (`227.0 MB`) (`-53.81 MB` / `-18.4%`).
  - Uncompressed User Assets reduced from `482.2 MB` (`Mesh 343.0 MB`, `Textures+Cubemaps 111.8 MB`) down to `291.7 MB` (`Mesh 209.1 MB`, `Textures 53.7 MB`, `Sounds 453.9 KB`, `Shaders 6.0 MB`) by removing `creta_hp.fbx` (`Traffic_Creta`), compressing textures/cubemaps to `ASTC_6x6 <=1024px`, and compressing audio to Vorbis.
