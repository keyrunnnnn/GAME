# 02. Vehicle Physics & Wheel Synchronization

**Last Updated:** 2026-12-08 (`fix/autopilot-all-v2`) — `CarController.cs` reduced to `855` lines after removing dead legacy drivetrain block (`A1`).

## 1. `Rigidbody` & Project Physics Settings
- **Project Time (`ProjectSettings/TimeManager.asset`):** `Fixed Timestep = 0.02 s` (`50 Hz`), `Maximum Allowed Timestep = 0.3333 s`.
- **Project Physics (`ProjectSettings/DynamicsManager.asset`):** `Gravity = (0, -9.81, 0) m/s^2`, `DefaultContactOffset = 0.01 m`.
- **Player Car `Rigidbody` (`CarController.Awake()`):**
  - `mass`: `780–2450 kg` loaded from per-vehicle `CarSpecSO` (all 13 prefabs now carry their matching `CarSpecSO` directly + `PlayerVehicleSpawner` reinforces via `VehicleCatalog.LoadCarSpec()`).
  - `centerOfMass`: shifted by `carSpec.centerOfMassOffset` (e.g., `(0, -0.45, 0.08)` on Thar, `(0, -0.36, 0.04)` on Gypsy).
  - `interpolation = RigidbodyInterpolation.Interpolate`, `collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic`.
- **Chassis `BoxCollider`:** Raised to `minY = +0.42 m` so chassis never high-centers on road seams.

## 2. Reverse Gear & Braking Mechanics (Fixed)
- **Root Cause Fixed (`Point 05`):** Previously, when holding the Reverse button while stationary (`forwardSpeedMs == 0`), `CarInputProvider` set `IsReversing = true` and `throttle = 1f`, causing `CarController` to immediately cancel `IsReversing = false` on the first `FixedUpdate` (`_throttleInput > 0.1f && forwardSpeedMs > -0.6f`) and accelerate **forward**.
- **Current Implementation:**
  - `CarController.ReverseButtonHeld` is set explicitly each frame by `CarInputProvider`.
  - When `ReverseButtonHeld && forwardSpeedMs < 0.8f`, `CarController` locks `IsReversing = true` and applies signed negative motor torque (`-0.90f * maxMotorTorque`).
  - When `ReverseButtonHeld` is released at low speed (`< 1.5 km/h`) or transitioning to gas (`< 3.5 km/h`), `IsReversing` clears cleanly back to forward drive.
  - Holding Reverse while moving forward (`> 2.5 km/h`) applies service braking first before engaging reverse.

## 3. Steering Response & Speed-Dependent Sensitivity (Fixed)
- **In `CarInputProvider.Update()`:**
  - Low speeds (`<= 25 km/h`): `1.0x` steering precision (full steering angle preserved).
  - High speeds (`25–100 km/h`): gently dampens steering authority (`1.0x -> 0.68x`) to prevent oversteer on mountain highways.
  - Smooth rate-limited `MoveTowards` (`10..16 rad/s` scaled by `HillDrive_SteerSens` `0.5f–1.8f`) prevents touch snapping while preserving keyboard/controller responsiveness.

## 4. Wheel Visual Synchronization & Wobble Elimination (Fixed)
- **`WheelVisualBinder.cs`:**
  - Computes exact rotation-independent local wheel centers from `MeshFilter.sharedMesh.bounds` (instead of world-space `Renderer.bounds`).
  - Splits FL/FR vs RL/RR using the vehicle's actual `WheelCollider` mid-Z (`(frontZ + rearZ) * 0.5f`), with a secondary geometric rescue pass for models with rear-shifted origins or non-standard wheel names.
  - **All 13/13 vehicles bind cleanly**, including `FortunerCar` (live PlayMode verified: `bound=True, fused=False, Bound 4 pivots (10,10,10,10 meshes)`).
- **`CarController.SyncAllWheelVisuals()`:**
  - Locks visual hub X/Z to `w.collider.transform.localPosition` and preserves clamped vertical Y suspension travel from `GetWorldPose`, completely eliminating vertical/sideways egg-wobble.
  - Separates front steering (`steerAngle` around Y for indices `0..1`) from axle spin (`_wheelSpinAngles[i] += rpm * 6f * dt` around X).

## 5. Known Remaining Physics Tech Debt
- `CarController.cs` (~1,120 lines) retains a legacy drivetrain helper block alongside the active Stage A2 block (`VEH-003`).
- Live continuous driving feel across all 13 vehicles on all 5 routes remains `NOT TESTED` end-to-end (unit + spawn + reverse-input verification passed).
