# Recommended Development Roadmap

> [!IMPORTANT]
> **Backup Recommendation:** Before executing STEP 02, commit all current uncommitted changes (`368+` files) to a dedicated branch/tag (e.g. `git checkout -b audit-baseline-v0.9.12` and tag `v0.9.12-audit`) so a clean rollback point exists.

---

## STEP 02 — Size Crush, Physics & Core Loop Quick Wins *(Recommended Next)*
1. **Fix `MeshDecimatorAndLodUtility` Showcase Path:** Point it to `"Assets/Resources/Prefabs/Showcase"`, decimate `Traffic_Fortuner` (`119.6 MB`), `Traffic_Alto800` (`47.7 MB`), `Traffic_G63` (`19.9 MB`), and remove `Assets/_Recovery` (`27.65 MB`) to bring APK under **`<120 MB`**.
2. **Fix Engine-Braking Thermal Bug:** Separate `serviceBrakeTorque` from `engineBrakeTorque` / `autoHoldBrakeTorque` in `CarController` before feeding `VehicleThermalSystem`.
3. **Surface Star Progression in UI:** Display `1–3` Stars on `DriveHudController` Summit Modal and `MainMenuController` Route Cards.
4. **Commit & Tag Baseline:** Clean git commit + tag for reproducibility.

## STEP 03 — Traffic Unification, Economy & Audio Juice
1. Retire legacy traffic scripts and roll out `RoadData` + `EncounterDirector` to `DevprayagRoute`, `HaldwaniNainital`, and `HillDrive`.
2. Add coin rewards, vehicle unlock progression, and 3–4 mission modes (Time Trial, Smooth Tourist Taxi, Rain Rescue, Cargo Descent).
3. Add `AudioMixer` + 3 distinct engine audio profiles (3-cyl Petrol, Turbo Diesel, V8) + toggleable haptics.

## STEP 04 — Play Store Launch Readiness
1. Fictionalize all 15 vehicle display names & de-badge textures; complete `Docs/LICENSES.md`.
2. Configure Release Keystore + Play App Signing, integrate Firebase Crashlytics + Analytics, and run a 60-minute physical Android device soak test (`<= 4 GB RAM`).
