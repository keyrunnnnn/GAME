# Vehicle Audio Architecture — STEP 04

- **`VehicleAudioConfigSO` (`ScriptableObject`):** Per-vehicle RPM (`idleRpm`, `maxRpm`), pitch curves (`minPitch`, `maxPitch`), `engineVolume`, `throttleLoadBoost`, `EngineCharacterType`, and clip references (`idleOrLowClip`, `ignitionClip`, `gearShiftClip`, `brakeSkidClip`, `gravelDirtClip`, `hornClip`).
- **`VehicleAudioController`:** Attached automatically to every spawned player vehicle in `PlayerVehicleSpawner.cs`. Smoothly interpolates engine pitch & volume from `CarController.CurrentRpm` and `ThrottleNormalized`, triggers gear-shift SFX with `0.35s` cooldown, and triggers impact SFX on collisions.
- **`AudioManager`:** Persistent `[AudioManager]` singleton managing Master, Engine, SFX, Environment, and Music volumes with `PlayerPrefs` persistence.
- **`HimalayanAmbienceController`:** Integrated across all 5 gameplay scenes (`UttarakhandRoute`, `JoshimathBugyalRoute`, `DevprayagRoute`, `HaldwaniNainital`, `HillDrive`).
