# UNITY PROJECT AUDIT REPORT — Hill Drive Uttarakhand

**Audit Date:** 8 Dec 2026 · **Unity:** `6000.6.11f1` (URP `17.6.0`) · **Target:** Android ARM64 / IL2CPP  
**Scope:** Read-only technical audit of scenes, prefabs, scripts, packages, assets, and build configuration.

---

## 1. Executive Summary
Hill Drive Uttarakhand has a strong core identity (Himalayan single-lane mountain driving, BRO parapets, river wading, 6 weather presets, custom Triplanar terrain, and a newly added 6-biome `JoshimathBugyalRoute` + `MainMenu` 3D showroom + `VehicleCustomizeUI`). All `13/13` available vehicles in `Resources/Vehicles/` are drivable with `0` missing scripts, and EditMode tests pass (`2/2`).

However, the project is **not yet launch-ready** due to:
1. **APK Bloat (`235.08 MB` vs `<150 MB`):** `0/13` `Showcase_*` prefabs are decimated and `GeneratedMeshes` holds `290.38 MB`.
2. **Missing Game Loop:** Stars are computed in code but not shown in UI; no currency, missions, or unlocks exist.
3. **Release & Legal Blockers:** No release keystore, real car brand trademarks in `VehicleCatalog`, and no Crashlytics/Analytics SDK.
4. **Traffic & Audio Gaps:** 3 traffic generations coexist (2 maps have 0 traffic); placeholder engine audio (`1.08 MB` total).

---

## 2. Detailed Audit Documents
- [PROJECT_INVENTORY.md](file:///D:/Unity/Projects/My%20project/Documentation/Project_Audit/PROJECT_INVENTORY.md) — Unity version, packages, 6 scenes, and asset sizes.
- [SYSTEM_STATUS.md](file:///D:/Unity/Projects/My%20project/Documentation/Project_Audit/SYSTEM_STATUS.md) — System-by-system classification (`Working`, `Partially working`, `Broken`, `Missing`, `Not tested`).
- [MAP_AUDIT.md](file:///D:/Unity/Projects/My%20project/Documentation/Project_Audit/MAP_AUDIT.md) — Map-by-map condition report across all 6 scenes.
- [VEHICLE_AUDIT.md](file:///D:/Unity/Projects/My%20project/Documentation/Project_Audit/VEHICLE_AUDIT.md) — Individual audit of all 13 drivable prefabs + 2 unavailable catalog entries.
- [BUG_AND_RISK_REGISTER.md](file:///D:/Unity/Projects/My%20project/Documentation/Project_Audit/BUG_AND_RISK_REGISTER.md) — P0–P3 prioritized issue register.
- [RECOMMENDED_DEVELOPMENT_ROADMAP.md](file:///D:/Unity/Projects/My%20project/Documentation/Project_Audit/RECOMMENDED_DEVELOPMENT_ROADMAP.md) — Backup strategy and phased STEP 02–04 plan.

---

## 3. Recommended GitHub / Asset Store Solutions (Audit Only — Nothing Installed)
- **Vehicle Physics:** Current `CarController` + `TyreAndSurfaceSystem` is already custom-tuned for Himalayan slopes; if replacing later, **NWH Vehicle Physics 2** (Asset Store, commercial) or **Unity WheelCollider + custom pacejka** is compatible, though keeping & refactoring `CarController` avoids breaking existing `CarSpecSO` tuning.
- **Mesh Optimization:** **UnityMeshSimplifier** (MIT, GitHub: `Whinarn/UnityMeshSimplifier`) for clean QEM decimation of `Traffic_Fortuner` / `Showcase_*` if higher visual fidelity than vertex-clustering is needed.
- **Crash & Analytics:** **Firebase Unity SDK** (Apache 2.0, `firebase/firebase-unity-sdk`) for Crashlytics + Analytics.
