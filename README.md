# HillDrive — Uttarakhand Mountain Driving (Unity URP)

A realistic 3D hill-driving game built in **Unity 6000.6.11f1 (URP)** for **PC & Android**, set on winding Uttarakhand mountain roads with a customizable Mahindra Thar SUV (`0627thar_.obj`).

---

## 1. Implemented Maps, Features & Project Structure

- **Main Menu & Thar Garage (`MainMenu.unity` — Build Index 0):**
  - Dual map launcher (**Himalayan Foothills** `4.6 km` & **Haldwani → Nainital NH-109** `3.8 km`) displaying per-scene best climb times.
  - **Thar Garage (`CarCustomizationApplier.cs`):** 5 body paint colors (`Crimson Red`, `Stealth Black`, `Pearl White`, `Himalayan Green`, `Rocky Sand`) and `4x4 AWD` vs `RWD` drivetrain toggle saved via `PlayerPrefs`.
- **Two Drivable Mountain Maps:**
  - `HillDrive.unity`: 2000m × 2000m Himalayan terrain, ~4.64 km mountain road with 6 hairpin switchbacks, 1,400 LOD Deodar Pine + flowering red **Buransh (Rhododendron)** trees, mist fog, and checkpoint gates.
  - `HaldwaniNainital.unity`: Small-scale real-GPS/elevation route (Kathgodam → Jeolikote → Naini Lake) with SRTM/DEM loader support under `Assets/Heightmaps/Nainital/`.
- **Thar 4x4 Physics, 4H/4L & Fuel System:**
  - `CarController.cs`: Substepped `WheelCollider` physics (`ConfigureVehicleSubsteps(5f, 12, 15)`), configurable `4x4 AWD` / `RWD` drivetrain, **4H / 4L Low-Range** toggle (`1.65x` torque multiplier, `48 km/h` cap — key `4` or Settings Drawer), slope auto-hold, and impact collision audio (`Impact_Thud.wav`).
  - `FuelSystem.cs` & `FuelPickup.cs`: RPM + 4L load-based fuel consumption, HUD fuel bar, and spinning roadside **Fuel Jerrycan** pickups (+35% fuel, 20s respawn).
- **Smart Oncoming Traffic & Road Hazards:**
  - `OncomingTrafficCar.cs`: 3 distinct oncoming vehicle prefabs (**TrafficCar**, **TrafficBus**, **TrafficPickup**) using forward `SphereCast` player detection to brake smoothly, flash headlight dippers, and honk on blind curves.
  - `RoadHazardZone.cs`: Dynamic `WaterCrossingHazard` and `MudSlideHazard` trigger zones reducing tire grip (`0.62x`) with splash/mud VFX.
- **Cockpit, Camera & Clean HUD:**
  - `CameraManager.cs`: Cycles **CHASE** (exponential frame-rate-independent `Lerp` follow), **HOOD**, and **FPV** (cockpit with rotating steering wheel and live speedometer needle driven by `CockpitDashboardAnimator.cs`).
  - **Zero-GC Cached HUD (`DriveHudController.cs`):** Steering wheel / tilt steering, separate **BRAKE**, **H-BRAKE**, **GAS**, **HORN**, `MENU` drawer (`SteerMode`, `Sensitivity`, `4H/4L`, `Lights`, `Weather`, `Switch Map`, `Main Menu / Garage`).
- **Performance & Batching Optimizations:**
  - `CarAndUiBuilder.CombineStaticCarMeshesPerMaterial()` merges the Thar body into shared-material combined meshes (cutting ~74 static renderers down to 6 body meshes + individual light emitters).
  - Single-box-collider barriers per 250m batched road chunk and tuned terrain LOD/detail distances (`heightmapPixelError=16`, `treeBillboardDistance=75`, `detailObjectDistance=45`).

### Folder Structure
```text
Assets/
  _Project/
    Audio/                 # Engine, Skid, Dirt, Pahadi Horn & Impact Thud WAVs
    Materials/             # Shared URP Lit & Particle materials
    Models/Thar/           # Imported 0627thar_.obj + batched body meshes
    Prefabs/
      TharCar.prefab       # Batched Thar prefab + FuelSystem + Customization + Cockpit
      Environment/         # DeodarPine, BuranshTree, TrafficCar/Bus/Pickup, FuelJerrycan, WaterCrossingHazard, MudSlideHazard, Barriers, Signs
    Scenes/
      MainMenu.unity       # Index 0 — Map selector & Thar Garage
      HillDrive.unity      # Index 1 — Himalayan Foothills (~4.64 km)
      HaldwaniNainital.unity # Index 2 — Haldwani → Nainital NH-109 (~3.8 km)
    Scripts/
      Camera/              # ChaseCameraController.cs, FixedAnchorCameraRig.cs, CameraManager.cs
      Editor/              # ProceduralAssetFactory, HimalayanTerrainGenerator, MountainRoadGenerator, HaldwaniNainitalGenerator, MainMenuBuilder, CarAndUiBuilder, AndroidMobileOptimizer
      Environment/         # WeatherAndAtmosphereController.cs
      Gameplay/            # RouteProgressManager.cs, OncomingTrafficCar.cs, FuelPickup.cs, RoadHazardZone.cs
      Input/               # CarInputProvider.cs
      UI/                  # TouchSteeringWheel.cs, HoldButton.cs, DriveHudController.cs, MainMenuController.cs
      Vehicle/             # CarController.cs, CarLightsController.cs, CarEffectsController.cs, CockpitDashboardAnimator.cs, FuelSystem.cs, CarCustomizationApplier.cs
```

---

## 2. How to Run in Unity Editor (PC) & Keyboard Controls

1. Open `Assets/_Project/Scenes/MainMenu.unity` (or either map directly) and press **Play**.
2. **Keyboard Controls:**
   - `W` / `Up Arrow` = Gas
   - `S` / `Down Arrow` = Brake / Reverse
   - `A` / `D` or `Left` / `Right` = Steer
   - `Space` = Handbrake
   - `4` = Toggle `4H / 4L` Low-Range
   - `C` = Cycle Camera (`Chase` → `Hood` → `FPV`)
   - `L` = Toggle Headlights
   - `V` = Cycle Weather (`Misty Morning` → `Golden Sunset` → `Mountain Rain` → `Alpine Snow`)
   - `H` = Horn
   - `R` = Reset Car to Last Checkpoint
3. Menu items under **`HillDrive > 1..7`** allow regenerating textures/audio/prefabs, terrain, roads, car/UI, real-data map, and Main Menu anytime.
