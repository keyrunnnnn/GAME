# Key Numeric Tunables, Paths & Verified Metrics

**Last Updated:** 2026-12-08 (`feature/full-autopilot-stabilization`, commit `17ff670`)

| Category | Parameter / Constant | Current Value | File / Location |
| :--- | :--- | :--- | :--- |
| **Git / Branch** | Active Branch / Baseline | `feature/full-autopilot-stabilization` (`17ff670`) | Repository HEAD |
| **Unity / Build** | Engine / URP / Backend | `6000.6.11f1` / URP `17.6.0` / IL2CPP ARM64 (API `26–36`) | `ProjectSettings/` |
| **Tests** | Automated Suite | `6/6 Passed` (EditMode & PlayMode) | `Assets/_Project/Tests/EditMode/HillDriveCoreTests.cs` |
| **Physics / Time** | `Fixed Timestep` / Gravity | `0.02 s` (`50 Hz`) / `(0, -9.81, 0)` | `ProjectSettings/TimeManager.asset` |
| **Drivetrain** | AWD Split / Brake / Handbrake | `45%` F / `55%` R, `3800 Nm` / `4500 Nm`, `ReverseButtonHeld` | `CarController.cs` |
| **Steering** | Speed Damping / Smooth Rate | `1.0x` (`<=25 km/h`) → `0.68x` (`100 km/h`), `10–16` `MoveTowards` | `CarInputProvider.cs` |
| **Steering Wheel** | `maxWheelAngle` / `deadzone` | `270–540 deg` (`360` default) / `2.0 deg` | `TouchSteeringWheel.cs` |
| **Horn** | Placement | Opposite steering side `(±130, 430)`, synced in `ApplySteeringSideLayout()` | `CarInputProvider.cs` |
| **FPV Camera** | Per-Car RHD Offset / Near Clip | Stored in `CarSpecSO.fpvCameraLocalOffset` (e.g., `(0.26, 1.62, 0.59)` Gypsy), `nearClipPlane = 0.08` | `FixedAnchorCameraRig.cs`, `CarSpecSO.cs` |
| **Gear Audio** | Automatic Shift Dip / Cooldown | `-0.10` upshift / `+0.08` downshift (`0.18s` dip, `0.55s` cooldown), `Impact_Thud` cleared | `VehicleAudioController.cs`, `Resources/AudioConfigs/` |
| **Audio Guard** | Startup Impact Guard / `PoA` | `Time.timeSinceLevelLoad < 2.0f`; `0` `playOnAwake` sources across 6 scenes & 32 prefabs | `VehicleAudioController.cs`, `CarEffectsController.cs` |
| **Lights** | Emission Boost / Fallback | Headlight `(3.5, 3.2, 2.6)`, Brake `(4.5, 0.15, 0.12)`, `HasAnyValidRenderer()` + auto-beams | `CarLightsController.cs` |
| **Traffic AI** | Active System / Configs | `EncounterDirector` on 5/5 maps (`12–19` prefabs, `5` `TrafficConfig_*.asset`), `IsOncomingTrafficEnabled` | `EncounterDirector.cs`, `Resources/TrafficConfigs/` |
| **Maps (5)** | Spline Lengths (All `10/10` Grounded) | Uttarakhand `7,408m`, HillDrive `4,635m`, Joshimath `3,655m`, Nainital `2,554m`, Devprayag `2,233m` | `Assets/_Project/Scenes/` |
| **Progression** | Save Key / XP per Level / Missions | `HillDrive_PlayerProgression_v1`, `500 XP/level`, `6` missions in `Resources/Missions/`, `100m` odometer | `PlayerProgressionManager.cs`, `MissionManager.cs`, `RouteProgressManager.cs` |
| **Quality / URP** | Presets (`Low / Bal / High`) | `renderScale`: `0.85 / 0.95 / 1.0`, `shadowDist`: `45 / 75 / 110`, Editor mutation guarded | `QualityPresetController.cs` |
| **Assets / APK** | `Resources/` Size / Latest APK | `10.58 MB` / `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk` (`182.04 MB`, pre-`17ff670`) | Disk measurement |
