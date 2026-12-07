# Audio System Audit — STEP 04 (Phase A)

**Branch:** `feature/step-04-vehicle-audio` · **Unity:** `6000.6.11f1`

## 1. Scene Audio Audit
| Scene | Active `AudioListener`s | `AudioSource`s | `HimalayanAmbienceController` |
|---|---:|---:|---:|
| `MainMenu` | `1` | `0` | `0` |
| `UttarakhandRoute` | `1` | `52` | `0` |
| `JoshimathBugyalRoute` | `1` | `5` | `0` |
| `DevprayagRoute` | `1` | `21` | `0` |
| `HaldwaniNainital` | `1` | `6` | `0` |
| `HillDrive` | `1` | `6` | `0` |

## 2. Existing Audio Assets (`Assets/_Project/Audio/`, `1.08 MB` total)
- `Engine_Loop_Placeholder.wav` (`86.2 KB`) — shared by all 13 vehicles
- `Engine_Ignition_Start.wav` (`107.7 KB`), `Engine_Water_Stall.wav` (`43.1 KB`)
- `Tire_Skid_Placeholder.wav` (`64.6 KB`), `Dirt_Gravel_Placeholder.wav` (`64.6 KB`), `Shoulder_Gravel_Loop.wav` (`64.6 KB`)
- `Water_Wading_Loop.wav` (`86.2 KB`), `Water_Splash.wav` (`51.7 KB`)
- `Horn_Pahadi.wav` (`28.0 KB`), `Impact_Thud.wav` (`15.1 KB`), `Cliff_Edge_Warning_Beep.wav` (`15.1 KB`)
- `Wind_Mountain_Loop.wav` (`129.2 KB`), `River_Distant_Rumble.wav` (`129.2 KB`), `Birds_Himalayan_Loop.wav` (`172.3 KB`), `Livestock_Moo_Bleat.wav` (`38.8 KB`)

## 3. Findings
1. **Shared Placeholder Engine:** All 13 vehicles use `Engine_Loop_Placeholder.wav` with no per-vehicle `ScriptableObject` profile.
2. **No Gear-Shift / Decel / Surface Audio Layers:** `CarEffectsController.cs` only drives a single engine pitch, skid, dirt, and horn.
3. **No `AudioManager` or Volume Sliders:** Only `AudioListener.volume` mute exists in `DriveHudController`; no Master/Engine/SFX/Environment/Music volume persistence.
4. **Environmental Ambience Unwired:** `HimalayanAmbienceController.cs` exists but is present in `0 / 5` gameplay scenes.
