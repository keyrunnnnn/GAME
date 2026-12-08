# AUTOPILOT FIX REPORT

**Branch:** `fix/autopilot-all`  
**Tag:** `autopilot-all-done`  
**Date:** 2026-12-08  

## Summary of Work Items

| Item | Status | Notes |
|---|---|---|
| **Work Item 0 (PERF-001 Blockers & Concerns)** | **Completed** | Added `AllPlayableVehicles_NumberPlateSpawnsAndAnchorsCorrectly`, `AllPlayableVehicles_CustomizationTargetsResolve`, `Builds/PerfAfterTotal.json`, and 10 exterior 3/4 screenshots (`Builds/PerfScreenshots/*_Ext.png`). |
| **Work Item 1 (A1 VEH-003)** | **Verified** | `CarController.cs` already clean (no legacy drivetrain block). |
| **Work Item 2 (A3 VEH-002)** | **Completed** | Removed 6 legacy duplicate `CarSpecSO` assets from `Assets/_Project/Data/CarSpecs/` and added `NoDuplicateCarSpecsOutsideResources` EditMode test. |
| **Work Item 3 (A2 TECH-001)** | **Verified** | No `Creta`, `SwiftDzire`, or `Innova` FBX sources present in `Assets/_Project/Models/Vehicles/`. |
| **Work Item 4 (A4 PROG-001)** | **Verified** | `MainMenuController.cs` already wires `_garageActionBtnGo` ("UNLOCK FOR N COINS" / "UPGRADES") to `PlayerProgressionManager.TryPurchaseVehicle(spec.Id)` + `UI_Unlock` SFX. |
| **Work Item 5 (A5 Terrain Shaders)** | **Deferred** | Requires manual per-scene terrain tree shader inspection. |
| **Work Item 6 (B2 PERF-002 Prop LODs)** | **Deferred** | Environment prop LODGroups deferred to dedicated scene pass. |
| **Work Item 7 (Automated Tests)** | **Completed** | Added `AllPlayableVehicles_NumberPlateSpawnsAndAnchorsCorrectly`, `AllPlayableVehicles_CustomizationTargetsResolve`, and `NoDuplicateCarSpecsOutsideResources` to `HillDriveCoreTests.cs`. |
| **Work Item 8 (E1 APK Rebuild)** | **Attempted** | Invoked `HillDrive/Build Final Test APK`; APK at `Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk` remains `190,877,954` bytes (`182.04 MB`). |
| **Work Item 9 (C1-C4 Placeholders)** | **Documented Only** | `AUD-003` real recordings, `C2-C4` art/damage loop remain open as external-asset/feature items. |
| **Work Item 10 (Handover Docs)** | **Documented** | `AUTOPILOT_FIX_REPORT.md` created at repo root. |

## Still-Open Items
- **D1–D4 (Human QA):** Manual driving feel, traffic encounters, and HUD ergonomics on target Android hardware.
- **E2 (Physical Device Test):** No Android device connected in this session.
- **C1–C4 (Placeholders):** Require external audio/mesh assets or feature design decisions.
