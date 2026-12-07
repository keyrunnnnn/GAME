# Vehicle Braking & Thermal Fix Report — STEP 02

- **Original Issue:** Engine braking (`engineBrakingTorque`), hill-start assist (`HillStartBrakeTorque`), and slope auto-hold (`autoHoldBrakeTorque`) were summed into `wc.brakeTorque`, which `VehicleThermalSystem` read directly to heat service brake rotors.
- **Root Cause:** `VehicleThermalSystem.UpdateBrakeThermals()` read `wc.brakeTorque` instead of actual driver-applied service brake torque.
- **Files Changed:**
  - `Assets/_Project/Scripts/Vehicle/CarController.cs` (added `public float ServiceBrakeTorque { get; private set; }` computed strictly from `_brakeInput * maxBrakeTorque * BrakeFadeMultiplier`).
  - `Assets/_Project/Scripts/Vehicle/VehicleThermalSystem.cs` (updated `UpdateBrakeThermals()` to read `car.ServiceBrakeTorque`).
- **Before / After:**
  - Before: Coasting downhill with engine braking or holding on a slope heated brake rotors.
  - After: Service brake temperature rises **only** when the driver applies service brakes; hill-start, auto-hold, ABS, handbrake, and reverse physics remain 100% unchanged.
- **Remaining Limitations:** Physical Android device descent soak test is **NOT TESTED** in this editor session.
