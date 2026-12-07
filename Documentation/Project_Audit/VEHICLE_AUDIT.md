# Vehicle Audit (All Catalog Vehicles)

**Summary:** `13 / 13` available vehicles in `Assets/Resources/Vehicles/` are **verified drivable** (`Rigidbody`, `4 WheelCollider`s, `CarController`, `FuelSystem`, `CarCustomizationApplier`, `0` missing scripts). `2` additional catalog entries (`DefenderCar`, `IsuzuCar`) have `IsAvailable = false` due to missing 3D models.

| # | Prefab (`Resources/Vehicles/`) | Mass (kg) | CarController | WheelColliders | Fuel | Customization | Enabled MRs | LODGroup | Status |
|---|---|---:|:---:|:---:|:---:|:---:|---:|:---:|---|
| 1 | `AltoCar.prefab` | 780 | Yes | 4 | Yes | Yes | 216 | 1 | Drivable |
| 2 | `BoleroCar.prefab` | 1880 | Yes | 4 | Yes | Yes | 39 | 1 | Drivable |
| 3 | `DusterCar.prefab` | 1480 | Yes | 4 | Yes | Yes | 37 | 1 | Drivable |
| 4 | `FortunerCar.prefab` | 2180 | Yes | 4 | Yes | Yes | 329 | 1 | Drivable |
| 5 | `G63Car.prefab` | 2350 | Yes | 4 | Yes | Yes | 53 | 1 | Drivable |
| 6 | `GypsyCar.prefab` | 1020 | Yes | 4 | Yes | Yes | 102 | 1 | Drivable |
| 7 | `HiluxCar.prefab` | 2220 | Yes | 4 | Yes | Yes | 70 | 1 | Drivable |
| 8 | `JimnyCar.prefab` | 1090 | Yes | 4 | Yes | Yes | 142 | 1 | Drivable |
| 9 | `RaptorCar.prefab` | 2450 | Yes | 4 | Yes | Yes | 39 | 1 | Drivable |
| 10 | `SafariCar.prefab` | 1825 | Yes | 4 | Yes | Yes | 74 | 1 | Drivable |
| 11 | `ScorpioNCar.prefab` | 1880 | Yes | 4 | Yes | Yes | 89 | 1 | Drivable |
| 12 | `TharCar.prefab` | 1750 | Yes | 4 | Yes | Yes | 43 | 1 | Drivable |
| 13 | `WranglerCar.prefab` | 1820 | Yes | 4 | Yes | Yes | 51 | 1 | Drivable |
| 14 | `DefenderCar` (Catalog) | — | — | — | — | — | — | — | `IsAvailable = false` (missing FBX) |
| 15 | `IsuzuCar` (Catalog) | — | — | — | — | — | — | — | `IsAvailable = false` (no model) |

### Key Vehicle Findings
- **Showcase Decimation Gap:** `0 / 13` `Resources/Prefabs/Showcase/Showcase_*.prefab` use decimated meshes (`MeshDecimatorAndLodUtility` targeted `"Assets/Resources/Showcase"` instead of `"Assets/Resources/Prefabs/Showcase"`), keeping raw high-poly meshes in the APK.
- **Trademark Risk:** All 15 catalog display names use real OEM trademarks (`Thar`, `Fortuner`, `G63`, `Wrangler`, `Alto 800`, etc.) with no documented licences.
- **Runtime Driving Feel:** Slope stability, suspension tuning, and FPV camera alignment across all 13 cars on Android hardware are **NOT TESTED** in this static/editor audit.
