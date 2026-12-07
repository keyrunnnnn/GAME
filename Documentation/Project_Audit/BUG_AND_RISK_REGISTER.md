# Bug and Risk Register

## P0 — Critical (Prevents Launch / Causes Bloat or Compliance Rejection)
1. **No Release Keystore Configured (`ProjectSettings.asset`):** `AndroidKeystoreName` is empty (`androidUseCustomKeystore: 0`). Play Console rejects debug-signed AABs.
2. **Real Brand Trademarks (`VehicleCatalog.cs`):** All 15 car names use real OEM trademarks (`Thar`, `Fortuner`, `G63`, `Wrangler`, `Alto 800`, etc.) with no documented OEM licences (`Docs/LICENSES.md` flags models/audio as unverified).
3. **APK Size Over Budget (`235.08 MB` vs `<150 MB` target):** `0/13` `Showcase_*` prefabs use decimated meshes; `Assets/_Project/GeneratedMeshes` holds `290.38 MB` (`Traffic_Fortuner` `119.57 MB`, `Traffic_Alto800` `47.72 MB`, duplicate `G63`/`Jimny` `103.11 MB`).

## P1 — High (Major Gameplay, Physics, or Structural Problem)
4. **Engine Braking Heats Service Brakes (`CarController.cs` + `VehicleThermalSystem.cs`):** `engineBrakingTorque`, `HillStartBrakeTorque`, and `autoHoldBrakeTorque` are summed into `wc.brakeTorque`, which `VehicleThermalSystem` reads directly to heat brake rotors.
5. **No Visible Game Loop / Progression:** `RouteProgressManager` computes `LastEarnedStars` (`1–3`), but no HUD or Menu UI displays Stars; no currency, missions, or vehicle unlocks exist.
6. **Three Traffic Generations Coexist (`2,900+` lines):** `DevprayagRoute` runs legacy-only traffic; `HaldwaniNainital` and `HillDrive` have **0 traffic**; `UttarakhandRoute` still references legacy `SingleLaneTrafficManager` alongside `EncounterDirector`.
7. **No Crash Reporting or Analytics SDK:** No Firebase Crashlytics / Analytics or Unity Cloud Diagnostics integrated.
8. **Placeholder Audio (`1.08 MB` total):** All 13 vehicles share `Engine_Loop_Placeholder.wav`; no `AudioMixer` bus separation.

## P2 — Medium (Quality & Architecture)
9. **`PlayerPrefs` Fragmentation:** 12 scripts bypass `GameSettings.cs` with raw `PlayerPrefs` calls.
10. **Scene Draw Calls:** `UttarakhandRoute.unity` has `5,652` MeshRenderers and `0` LODGroups.
11. **Single Global FPV Camera Offset:** `FixedAnchorCameraRig` uses `(0, 1.48, 0.55)` for all 13 vehicles regardless of cabin height.
12. **Hindi Localization Incomplete:** Only 24 keys exist in `LocalizationManager.cs`; `ToggleLanguage()` is only called in dev-only `DebugPanel.cs`.
13. **Unused `Assets/_Recovery` (`27.65 MB`)** committed/present in `Assets/`.

## P3 — Low (Polish & Optional Enhancement)
14. **Zero Haptics:** No `Handheld.Vibrate` / Android haptic feedback on impacts, gravel, or cliff warnings.
15. **Separate 3D Fender / Alloy Wheel Mesh Packs:** Not present in project assets (customization currently uses `MaterialPropertyBlock` finishes).
