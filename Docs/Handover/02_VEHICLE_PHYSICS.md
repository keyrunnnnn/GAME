# 02. Vehicle Physics

## 1. `Rigidbody` & Project Physics Settings
- **Project Time (`ProjectSettings/TimeManager.asset`):** `Fixed Timestep = 0.02 s` (50 Hz), `Maximum Allowed Timestep = 0.3333 s`.
- **Project Physics (`ProjectSettings/DynamicsManager.asset`):** `Gravity = (0, -9.81, 0) m/s^2`, `DefaultSolverIterations = 6`, `DefaultSolverVelocityIterations = 1`, `DefaultContactOffset = 0.01 m`, `DefaultMaxAngularSpeed = 50 rad/s`, `LayerCollisionMatrix = all layers collide (0xfff...)`.
- **Player Car `Rigidbody` (`CarController.Awake()`):**
  - `mass`: `780–2350 kg` (per car, e.g., `TharCar = 1750 kg`).
  - `linearDamping` (drag): `0.06` (`CarController`), `angularDamping`: `0.65`.
  - `centerOfMass`: shifted by `centerOfMassOffset` (e.g., `(0, -0.45, 0.08)` on Thar) to prevent tipping on hairpins.
  - `interpolation = RigidbodyInterpolation.Interpolate`, `collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic`.
- **Chassis `BoxCollider`:** Raised to `minY = +0.42 m` (`center.y = 1.135`, `size.y = 1.43` on Thar) so chassis never scrapes or high-centers on road seams.

## 2. `WheelCollider` Tuning (`CarController.ApplyWheelTuning()`)
On `TharCar.prefab`: `radius = 0.423 m`, `suspensionDistance = 0.24 m`, `targetPosition = 0.45`.
- `suspensionSpring.spring = 38000 N/m`, `suspensionSpring.damper = 5200 Ns/m` (overridden by `CarSpecSO`).
- `forwardFriction.stiffness = 1.45 * _surfaceGripMultiplier * _hazardGripMultiplier`.
- `sidewaysFriction.stiffness = (isFront ? 1.55 : 1.55 * 0.96) * _surfaceGripMultiplier * _hazardGripMultiplier`.

## 3. Core Drive Loop (`CarController.ApplyRealisticDriveAndBrakes()`)
```csharp
if (IsReversing)
{
    if (_throttleInput > 0.05f && SpeedKmh < maxReverseSpeedKmh)
        totalMotorTorque = -_throttleInput * maxMotorTorque * 0.90f * EngineThermalPowerMultiplier;
    if (_brakeInput > 0.05f)
    {
        brakeTorque = _brakeInput * maxBrakeTorque * BrakeFadeMultiplier;
        if (forwardSpeedMs < 0.8f && forwardSpeedMs > -0.8f)
            brakeTorque = Mathf.Max(brakeTorque, handbrakeTorque);
    }
}
else
{
    if (_throttleInput > 0.05f && SpeedKmh < topSpeed)
    {
        float curveMult = realisticTorqueCurve.Evaluate(CurrentRpm);
        float gearLeverage = (CurrentGearIndex == 0 || IsReversing) ? 1.75f : (CurrentGearIndex == 1 ? 1.35f : 1.0f);
        float gearMult = sixSpeedRatios[CurrentGearIndex] / sixSpeedRatios[0];
        totalMotorTorque = _throttleInput * maxMotorTorque * transferMultiplier * gearLeverage
                         * Mathf.Lerp(0.65f, 1.0f, gearMult) * curveMult * (1f - EngineStrain * 0.20f) * EngineThermalPowerMultiplier;
    }
}
```
- **Drivetrain Simplification (Brief #2 Phase 5):** `ApplyTorqueToAxles()` currently forces **permanent All-Wheel Drive** (`45%` front / `55%` rear, split equally `50/50` across left/right wheels) regardless of `mode4WD` or `diffLockEnabled`.
- **Gearbox:** 6-speed ratios `{ 4.15, 2.75, 1.85, 1.35, 1.00, 0.78 }`, `finalDriveRatio = 3.85`, `reverseGearRatio = 3.40`, `idleRpm = 900`, `maxRpm = 6200`, `upshiftRpm = 5100`, `downshiftRpm = 2150`, `gearShiftDuration = 0.30 s`.
- **Engine Braking & HDC:** Off-throttle descent (`PitchAngle < -3.0 deg`) applies `engineBrakingCompressionTorque = 650 Nm * (ratio / ratio0) * (0.8 + 0.6 * descentFactor)`. Optional HDC caps descent at `10 km/h` (or `6 km/h` in 4L) up to `3200 Nm`.
- **Clutch / Stall:** `allowStalling = false` by default; `IsEngineStalled` only triggers on water hydro-lock (`> 0.60 m`) or critical thermal shutdown (`>= 135 deg C`).

## 4. Steering, Braking, Stability & Reset
- **Steering:** Speed-sensitive max angle lerping from `28 deg` (`0 km/h`) to `9.5 deg` (`>= 70 km/h`), exponent `1.35`, smooth speed `5.5`. Supports `TouchSteeringWheel`, `Tilt` (accelerometer `sensitivity = 1.45`, `deadzone = 0.06`), and `Buttons`.
- **Braking:** `maxBrakeTorque = 3800 Nm`, `handbrakeTorque = 4500 Nm`. Single Brake button acts as service brake while moving and holding brake when `|forwardSpeedMs| < 0.8 m/s`.
- **Stability:** Anti-roll bars (`6500` front / `5500` rear), velocity-proportional downforce (`35 * speed`), slope auto-hold (`2200 Nm` when `slope <= 28 deg`, `speed < 1.2 m/s`, `_throttleInput < 0.08`).
- **Reset (`ResetCar()`):** Resets to `PlayerVehicleSpawner.InitialSpawnPosition` (or lifts `1.6 m` upright), zeroes velocities, resets gear/RPM/stall.

## 5. Surface, Edge-Fall, Thermal & Tyre Systems
- **Edge Physics (`SurfaceDetector.cs`):**
  - **65% Sloped Shoulder:** 1 tyre off edge never falls; fall triggers only when `areTwoWheelsSameSideOffEdge && isCenterOfMassOverEdge` (`CoM > safeHalfWidth + 0.65 m`) or `tilt > 42 deg` for `> 1.2 s`. Auto-respawns at last checkpoint or road centerline if drop `> 22 m` (`fallDropThresholdMeters`) or falling `> 4.5 s`.
  - **35% Sheer Vertical Cut (`UttarakhandRouteConfig.IsSheerCutNormalized(t)`):** `t in [0.14..0.25], [0.45..0.57], [0.76..0.88]`. Any 1 tyre off the sheer edge (`totalOffCount >= 1`) triggers immediate unrecoverable drop (`11.5 m/s^2`).
- **Thermal Model (`VehicleThermalSystem.cs`):**
  - Sea-level `25 C` dropping `6.5 C / 1000 m`.
  - Brakes heat via `brakeHeatRate = 28`, cool via air (`0.45`) + ambient (`0.08`). Fade starts at `230 C`, bottoms out at `0.40x` at `480 C`.
  - Engine normal `90 C`, warning `115 C`, power loss at `125 C` (down to `0.40x`), forced shutdown at `135 C`.
- **Tyre Pressure & Chains (`TyreAndSurfaceSystem.cs`):**
  - 8 surfaces (`Tarmac` `1.45/1.55`, `WetTarmac` `1.10/1.18`, `GravelSoil` `0.85/0.90`, `SoftShoulder` `0.55/0.60`, `Mud` `0.45/0.48`, `RiverRocks` `0.68/0.72`, `Snow` `0.38/0.42`, `Ice` `0.18/0.20`).
  - Low PSI (`15–22`) gives up to `+25%` grip on loose terrain with higher drag; high PSI (`34–40`) reduces tarmac drag.
  - Snow chains boost Snow (`+75%`), Ice (`+85%`), Mud (`+35%`), but penalize dry tarmac top speed.

## 6. Per-Car Specifications (`CarSpecFactory.cs` & `VehicleCatalog.cs`)
| Vehicle ID | Display Name | Mass (kg) | Max Torque (Nm) | Top Speed (km/h) | Brake / H-Brake (Nm) | Tank (L) / Duration (s) |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| `TharCar` | Mahindra Thar 4x4 | 1750 | 2400 | 110 | 3800 / 4500 | 57 L / 420 s |
| `BoleroCar` | Mahindra Bolero | 1880 | 2750 | 102 | 4200 / 4800 | 60 L / 450 s |
| `AltoCar` | Maruti Alto 800 | 780 | 1250 | 118 | 2200 / 2800 | 35 L / 540 s |
| `WranglerCar` | Jeep Wrangler Rubicon | 1820 | 2650 | 116 | 4000 / 4600 | 68 L / 430 s |
| `DusterCar` | Renault Duster AWD | 1480 | 2250 | 122 | 3400 / 4000 | 50 L / 480 s |
| `G63Car` | Mercedes-AMG G63 | 2350 | 3250 | 134 | 5200 / 5500 | 96 L* / — |
| `ScorpioCar` | Mahindra Scorpio Classic | 1820 | 2550 | 115 | *(catalog only)* | *(uses CarController defaults)* |
| `ScorpioNCar` | Mahindra Scorpio N | 1880 | 2800 | 120 | *(catalog only)* | *(uses CarController defaults)* |
| `DefenderCar` | Land Rover Defender | 2100 | 3100 | 125 | *(catalog only)* | *(uses CarController defaults)* |
| `FortunerCar` | Toyota Fortuner 4x4 | 2180 | 2900 | 124 | *(catalog only)* | *(uses CarController defaults)* |
| `HiluxCar` | Toyota Hilux Adventure | 2220 | 3000 | 118 | *(catalog only)* | *(uses CarController defaults)* |
| `GypsyCar` | Suzuki Gypsy 4x4 | 1020 | 1850 | 112 | *(catalog only)* | *(uses CarController defaults)* |
| `JimnyCar` | Suzuki Jimny 4x4 | 1090 | 1950 | 114 | *(catalog only)* | *(uses CarController defaults)* |
| `RaptorCar` | Ford F-150 Raptor | 2450 | 3400 | 130 | *(catalog only)* | *(uses CarController defaults)* |
| `SafariCar` | Tata Safari | 1825 | 2600 | 118 | *(catalog only)* | *(uses CarController defaults)* |

## 7. Known Physics Issues
- `CarSpecSO` assets live in `Assets/_Project/Data/CarSpecs/` (not `Resources`), so `VehicleCatalog.LoadCarSpec()` returns `null` in Android builds (only `CarSpecFactory`-built assets in Editor work; runtime falls back to serialized prefab values).
- Only 6 of 15 vehicles have `CarSpecSO` assets; the other 9 rely on `VehicleCatalogBuilder` prefab overrides.
- `CarController.ApplyTorqueToAxles()` temporarily ignores `2H/4L` and `diffLock` per Brief #2 Phase 5 simplification.
- `TyreAndSurfaceSystem.SetSurfaceGripMultiplier` vs `SurfaceDetector.SetSurfaceGripMultiplier`: both call `car.SetSurfaceGripMultiplier()`, so whichever runs last in `FixedUpdate()` overwrites `_surfaceGripMultiplier`!
