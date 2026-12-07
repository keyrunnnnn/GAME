# APK Size Comparison — STEP 02

- **Baseline APK (before STEP 02):** `HillDrive_0.9.12_dev.apk` = **`235.08 MB`** (`246,494,397` bytes)
- **Target:** `< 150 MB`
- **Optimizations Applied in STEP 02:**
  - Fixed `MeshDecimatorAndLodUtility` path so all `13/13` `Resources/Prefabs/Showcase/*.prefab` now reference `56` decimated `.asset` meshes + `13` `LODGroup`s instead of raw high-poly FBX/OBJ meshes.
  - Preserved `Assets/_Recovery/` (`27.65 MB`) and `Assets/_Project/GeneratedMeshes/` (`290.38 MB`) untouched per strict safety rules.
- **Post-STEP 02 Android APK Size:** **NOT YET REBUILT** (requires running a full ~20-minute IL2CPP + Gradle Android build after STEP 02 edits; will be measured in the next build).
- **Recommendation:** After verifying STEP 02, run `HillDrive -> Build -> Dev APK` (or `Release AAB`) to measure exact post-decimation APK size; if still `> 150 MB`, re-bake `Traffic_Fortuner` (`119.57 MB`) and `Traffic_Alto800` (`47.72 MB`) in `GeneratedMeshes/`.
