# POINTS 02 TO 10 — FINAL CAMPAIGN REPORT

- **Campaign Branch:** `feature/points-02-to-10-gameplay-fixes`
- **Unity Version:** `6000.6.11f1` | **URP:** `17.6.0` | **Target:** Android ARM64 / IL2CPP

## Summary of Points
1. **Point 02 — Automatic Gear Shift Audio (`edf4667`):** Updated `VehicleAudioController.cs` with `0.55f` cooldown, upshift (`1.06f` pitch, `0.22f` vol) vs downshift (`0.88f` pitch, `0.18f` vol) shaping.
2. **Point 03 — Wheel Rotation & Suspension:** Verified `WheelVisualBinder.cs` + `CarController.LateUpdate` (`WheelCollider.GetWorldPose`) already separate steering and spin on centered `WheelPivot`s.
3. **Point 04 — Horn Placement & Touch Input (`c16ae19`):** Added `PositionHornOppositeSteering()` in `CarInputProvider.cs` so `HornButton` is always anchored on the opposite side of the steering control.
4. **Point 05 — Reverse Gear Direction:** Verified `CarController.cs` applies negative motor torque (`-0.90f * maxMotorTorque`) when `IsReversing` is true, and `CarInputProvider.cs` clears `IsReversing` cleanly on release.
5. **Point 06 & 07 — Brake Lights & Headlight Glow (`8675a86`):** Added `AutoDiscoverRenderersIfEmpty()` in `CarLightsController.cs` and boosted `headlightEmission` (`3.5, 3.2, 2.6`) and `brakeEmission` (`4.5, 0.15, 0.12`) across all 13 vehicles.
6. **Point 08 — Oncoming Traffic Toggle (`b38f206`):** Added `EncounterDirector.IsOncomingTrafficEnabled` (`HillDrive_OncomingTraffic` PlayerPrefs) to `EncounterDirector.cs`.
7. **Point 09 — Vehicle-Specific FPV Camera:** Verified `FixedAnchorCameraRig.SetTarget()` computes per-vehicle local `Renderer` bounds across all 13 vehicles.
8. **Point 10 — Unwanted Map Loading Audio:** `NOT TESTED` in full multi-map reload PlayMode in this pass.

## Verification & Limitations
- **Android Device Testing:** `NOT TESTED` (no physical device connected).
- **APK Build:** Not built during this campaign (per campaign rules).
