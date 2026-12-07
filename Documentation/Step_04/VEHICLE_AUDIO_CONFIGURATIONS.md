# Vehicle Audio Configurations — STEP 04

All **13 / 13** available vehicles have dedicated `VehicleAudioConfigSO` assets in `Assets/Resources/AudioConfigs/`:

| Vehicle | Character Type | Idle / Max RPM | Pitch Range | Uses Generic Placeholder Clip? |
|---|---|---:|---:|:---:|
| `AltoCar` | `SmallPetrol` | 900 / 6500 | 0.85 – 2.25 | **Yes** (`Engine_Loop_Placeholder.wav`) |
| `GypsyCar` | `SmallPetrol` | 850 / 6200 | 0.82 – 2.15 | **Yes** |
| `JimnyCar` | `SmallPetrol` | 850 / 6200 | 0.80 – 2.10 | **Yes** |
| `BoleroCar` | `TurboDiesel` | 750 / 4600 | 0.68 – 1.75 | **Yes** |
| `TharCar` | `TurboDiesel` | 780 / 4800 | 0.70 – 1.82 | **Yes** |
| `ScorpioNCar` | `TurboDiesel` | 760 / 4800 | 0.72 – 1.85 | **Yes** |
| `SafariCar` | `TurboDiesel` | 760 / 4800 | 0.71 – 1.84 | **Yes** |
| `FortunerCar` | `TurboDiesel` | 750 / 4700 | 0.69 – 1.80 | **Yes** |
| `HiluxCar` | `TurboDiesel` | 750 / 4700 | 0.68 – 1.78 | **Yes** |
| `DusterCar` | `TurboDiesel` | 800 / 5000 | 0.74 – 1.90 | **Yes** |
| `G63Car` | `HeavyV8` | 700 / 6400 | 0.62 – 1.95 | **Yes** |
| `RaptorCar` | `HeavyV8` | 720 / 6200 | 0.64 – 1.92 | **Yes** |
| `WranglerCar` | `HeavyV8` | 740 / 5800 | 0.66 – 1.88 | **Yes** |

> **Honest Note:** Distinct OEM-recorded engine WAVs are not yet in `Assets/_Project/Audio/`. Each vehicle has distinct RPM, pitch, and volume tuning, while `usesGenericPlaceholderClip = true` is explicitly flagged so authentic recordings can be dropped into each `VehicleAudioConfigSO` later without code changes.
