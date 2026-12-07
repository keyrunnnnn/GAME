# Mesh Optimization Report — STEP 02

- **Original Issue:** `MeshDecimatorAndLodUtility.cs` scanned `"Assets/Resources/Showcase"` instead of `"Assets/Resources/Prefabs/Showcase"`. As a result, `0 / 13` Showcase prefabs used decimated meshes.
- **Root Cause:** Incorrect folder path string in `MeshDecimatorAndLodUtility.DecimateAllHeavyVehicles()`.
- **Files Changed:** `Assets/_Project/Scripts/Editor/MeshDecimatorAndLodUtility.cs` (line 37), plus `13` updated `Assets/Resources/Prefabs/Showcase/Showcase_*.prefab` and `56` decimated `.asset` meshes in `Assets/_Project/Models/Decimated/`.
- **Implementation:** Updated the `AssetDatabase.FindAssets` path to `"Assets/Resources/Prefabs/Showcase"` and executed `DecimateAllHeavyVehicles()` in Unity Editor.
- **Before / After:**
  - Before: `0 / 13` Showcase prefabs decimated, `0 / 13` had `LODGroup`.
  - After: **`13 / 13`** Showcase prefabs processed, **`56` meshes decimated**, **`13` `LODGroup`s added**. Original source FBX/OBJ/GLB models preserved untouched.
- **Remaining Limitations:** `Assets/_Project/GeneratedMeshes` (`Traffic_Fortuner` `119.57 MB`, `Traffic_Alto800` `47.72 MB`) was not deleted to preserve scene/prefab integrity pending dedicated traffic prefab re-bake.
