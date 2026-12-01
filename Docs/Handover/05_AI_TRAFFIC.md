# 05 — AI Traffic & Roadside Obstacles

**Status Summary:**
- **Legacy Single-Lane Traffic (`SingleLaneTrafficManager` + `SingleLaneTrafficCar`):** `PARTIAL / BROKEN` — Currently active in `UttarakhandRoute.unity`, but suffers from non-physics `transform.SetPositionAndRotation()` movement in `Update()`, world-space `SphereCastAll` detection failures on sharp hairpins, and deadlock/jitter issues.
- **Legacy Oncoming Traffic (`OncomingTrafficCar`):** `PARTIAL` — Simpler spline-follower script used/available for basic oncoming spawns (`HaldwaniNainital` / early scenes).
- **New Kinematic Traffic Architecture (R1 + R2):** `PARTIAL` — R1 (`RoadData.cs`, 57 passing bays) and R2 (`KinematicTrafficAgent.cs`, verified at `0.000m` spline deviation across 148 checkpoints) are implemented and tested; **R3–R5** (oncoming detection, braking, honking, yield negotiation, bay reversing/tucking, and `EncounterDirector`) are **NOT IMPLEMENTED**.
- **Roadside Livestock (`RoadsideLivestock`):** `WORKING` — Pahadi cows and mountain goats idle on the narrow road, react to player approach or horn (`CarEffectsController.OnPlayerHornHonked`), and trot onto the shoulder.

---

## 1. Architecture Overview (Mid-Transition)

The project's AI traffic in `UttarakhandRoute.unity` is mid-way through a full architectural replacement (Phases R1–R5):

| System | Scripts | Status | Role |
| :--- | :--- | :--- | :--- |
| **Legacy Traffic Pool & State Machine** | `Assets/_Project/Scripts/Gameplay/Traffic/SingleLaneTrafficManager.cs`<br>`Assets/_Project/Scripts/Gameplay/Traffic/SingleLaneTrafficCar.cs`<br>`Assets/_Project/Scripts/Gameplay/Traffic/PassingBayRegistry.cs`<br>`Assets/_Project/Scripts/Gameplay/Traffic/IYieldDecisionPolicy.cs` | `PARTIAL / BROKEN` | Active in `UttarakhandRoute.unity` (`maxActiveVehicles = 8`, 70% oncoming / 30% same direction). |
| **Simple Oncoming Car** | `Assets/_Project/Scripts/Gameplay/OncomingTrafficCar.cs` | `PARTIAL` | Lightweight downhill spline mover with `SphereCast` brake check (`26m`) and horn trigger (`38m`). |
| **New Kinematic Traffic (R1–R2)** | `Assets/_Project/Scripts/Gameplay/Traffic/RoadData.cs`<br>`Assets/_Project/Scripts/Gameplay/Traffic/KinematicTrafficAgent.cs` | `PARTIAL` (R1+R2 done; R3–R5 pending) | Replacement architecture: pure spline-`s` kinematic agents using `Rigidbody.MovePosition` / `MoveRotation` + authored/auto-generated hillside passing bays. |
| **Removed Overhead UI** | `Assets/_Project/Scripts/Gameplay/Traffic/OverheadTrafficBillboard.cs` | `BROKEN / REMOVED` | `SingleLaneTrafficCar.Awake()` explicitly destroys any `OverheadTrafficBillboard` children (legacy floating text/billboard removed per user feedback). |
| **Roadside Livestock** | `Assets/_Project/Scripts/Environment/RoadsideLivestock.cs` | `WORKING` | Cows and goats blocking the road until honked at or waited out (`3.2s`). |

---

## 2. Legacy Traffic System (Currently Active in `UttarakhandRoute`)

### 2.1 Pooling & Spawning (`SingleLaneTrafficManager`)
- **File:** `Assets/_Project/Scripts/Gameplay/Traffic/SingleLaneTrafficManager.cs`
- **Pool Size & Policy:** `maxActiveVehicles = 8` (target 7–9 cars along the route), `oncomingProbability = 0.70f` (70% oncoming `travelDirection = -1`, 30% same direction `+1`), `defaultCruiseSpeedMs = 7.5f` (~27 km/h).
- **Streaming Bounds:**
  - Ahead spawn window: `minSpawnDistanceAhead = 65f` to `maxSpawnDistanceAhead = 150f`
  - Behind spawn window: `minSpawnDistanceBehind = 75f` to `maxSpawnDistanceBehind = 160f`
  - Despawn distance: `despawnDistance = 270f`
  - Check interval: `spawnCheckInterval = 3.0f`
- **Guaranteed Initial Encounter:** `StageGuaranteedInitialEncounter()` spawns an oncoming car early on the route so the player encounters traffic quickly.

### 2.2 State Machine (`SingleLaneTrafficCar`)
- **File:** `Assets/_Project/Scripts/Gameplay/Traffic/SingleLaneTrafficCar.cs` (803 lines)
- **States (`TrafficState` enum):**
  1. `Driving` — Cruises at `7.5 m/s` (`~27 km/h`), checks `IsPlayerLaterallyClear()` to hug the edge (`5.0 m/s`) if the player has already pulled aside, or calls `CheckObstacleAhead()` (`detectionDistance = 15.0f`, `stopDistanceBuffer = 9.0f`).
  2. `DetectOncoming` — Transitions to `BrakingAndStopping`.
  3. `BrakingAndStopping` — Decelerates at `brakeDeceleration = 12.0f m/s^2`.
  4. `HonkingAndWarning` — Plays mountain horn (`honkDuration = 1.4f`) and flashes headlight dippers via `MaterialPropertyBlock` (`_EmissionColor`).
  5. `DecidingYield` — Evaluates `IYieldDecisionPolicy` (`YieldPolicyFactory`).
  6. `ReversingToBay` — Reverses along spline at `reverseSpeedMs = 2.4f` (`~8.6 km/h`) while checking `CheckObstacleBehind()` (`rearCheckDistance = 7.5f`). Calls `NotifyYieldCascade()` if another AI car is behind it.
  7. `TuckingIntoBay` — Creeps at `1.8 m/s` while steering laterally (`passingBayTuckOffset = 1.45f` towards `_targetBay.hillsideDirection`, `max 4.0s`).
  8. `WaitingInBay` — Waits until `CheckPlayerHasPassed()` (`forwardDot < -2.5f` or `lateralDist >= 1.9f`) or `5.5s` anti-deadlock timeout (`_stateTimer >= 5.5f`).
  9. `ResumingDrive` — Steers back to centerline (`0f` lateral offset) at `70%` cruise speed.

### 2.3 Pluggable Yield Policies (`IYieldDecisionPolicy.cs`)
- **File:** `Assets/_Project/Scripts/Gameplay/Traffic/IYieldDecisionPolicy.cs`
- **Enum `YieldRuleType`:**
  - `AiAlwaysYields = 0` (Default in `SingleLaneTrafficManager` & `SingleLaneTrafficCar`)
  - `DownhillYieldsToUphill = 1` (`MountainRightOfWayPolicy`: yields if `splineGrade * TravelDirection < -2.0f`)
  - `UphillYieldsToDownhill = 2` (Defined in enum, falls through to `AiAlwaysYieldsPolicy` in `YieldPolicyFactory`)
  - `SmallerYieldsToLarger = 3` (Defined in enum, falls through to `AiAlwaysYieldsPolicy` in `YieldPolicyFactory`)
  - `CloserToBayYields = 4` (Mapped to `MountainRightOfWayPolicy` in `YieldPolicyFactory`)

### 2.4 Why the Legacy System Fails (Root-Cause Diagnosis)
1. **Non-physics `Update()` teleportation:** `AlignTransformToSpline()` updates `transform` directly in `Update()` rather than `Rigidbody.MovePosition()` / `MoveRotation()` in `FixedUpdate()`, even though `Awake()` sets `rb.isKinematic = true` and `RigidbodyInterpolation.Interpolate`. This causes physics/visual desync and rough collisions with the player's dynamic `CarController`.
2. **World-space `SphereCastAll` blind spots on hairpins:** `CheckObstacleAhead()` casts in `transform.forward` (world space), which shoots off the road on tight Himalayan switchbacks instead of following spline distance `s`.
3. **Hardcoded `5.5s` bay wait timeout:** In `UpdateWaitingInBay()`, if the player is still negotiating a tight corner after `5.5s`, the AI car pulls back out into the single lane, causing head-on deadlocks.
4. **Bay interval mismatch:** `PassingBayRegistry` generates bays every `190f` m (`bayStartOffsetMeters = 20f`, `bayEndOffsetMeters = 65f`, `bayWidth = 5.5f`), which can leave long stretches without a nearby reverse bay.
5. **Ground-snapping raycast fragility:** `AlignTransformToSpline()` uses `RaycastAll` to snap to terrain/road meshes, which historically caused floating wheels or vehicle clipping on steep grades.

---

## 3. New Kinematic Traffic Architecture (Phases R1–R2 Complete)

To replace the legacy system cleanly, Phases R1 and R2 were implemented under `Assets/_Project/Scripts/Gameplay/Traffic/`:

### 3.1 Phase R1: `RoadData` (`WORKING`)
- **File:** `Assets/_Project/Scripts/Gameplay/Traffic/RoadData.cs`
- **Spline Helpers:** Evaluates world position, tangent, right vector, and curvature along spline distance `s` (`0` to `7,404 m` on `UttarakhandRoute`).
- **Passing Bays:**
  - Stores a list of `PassingBay` structs (`sStart`, `sEnd`, `side` = hill side, `width`, `maxVehicleClass`, and authored tuck waypoints into/out of the bay pocket).
  - Auto-generates bays at `80–150 m` spacing if none are authored.
  - **Verified in `UttarakhandRoute.unity`:** **57 passing bays** along the `7,404 m` spline, spacing `91.7 m–165.7 m`, **57/57 verified on the hillside** (never on the valley drop side).
  - Includes Editor Gizmos drawing passing bays, `50 m` `s`-ticks, and AI state labels.

### 3.2 Phase R2: `KinematicTrafficAgent` (`WORKING` for spline motion)
- **File:** `Assets/_Project/Scripts/Gameplay/Traffic/KinematicTrafficAgent.cs`
- **Core Design:**
  - Pure kinematic spline follower (`Rigidbody.isKinematic = true`, moved via `MovePosition` / `MoveRotation` in `FixedUpdate()`).
  - No `WheelCollider`s or physics steering; position is `(s, lateralOffset)`.
  - Visual wheel spin + light fake suspension pitch/roll.
  - Physical colliders retained so the player can scrape or collide with AI vehicles.
- **Verification:** Tested across **148 checkpoints** along the `UttarakhandRoute` spline with **`0.000 m` deviation**.

### 3.3 Pending Phases (R3–R5 — `NOT IMPLEMENTED`)
- **R3:** Spline-`s` oncoming detection (`DetectOncoming`), smooth braking (`BrakeStop`), horn + HUD indicator (`Honk`).
- **R4:** Yield negotiation (`Negotiate`), reversing along `s` (`ReverseToBay`), tucking into `RoadData` hillside bay waypoints (`TuckInBay`), waiting (`WaitInBay`), and exiting (`ResumeCruise`).
- **R5:** `EncounterDirector` (replacing `SingleLaneTrafficManager`) to manage 7–9 active kinematic agents across the route, hook up all imported traffic vehicle prefabs cleanly, and retire `SingleLaneTrafficManager` / `SingleLaneTrafficCar`.

---

## 4. Roadside Livestock (`RoadsideLivestock`)

- **File:** `Assets/_Project/Scripts/Environment/RoadsideLivestock.cs` (309 lines)
- **Types:** `LivestockType.PahadiCow`, `LivestockType.MountainGoat`
- **States:** `IdleOnRoad` -> `Alert` -> `TrottingToShoulder` -> `GrazingOnShoulder`
- **Behavior:**
  - Subscribes to `CarEffectsController.OnPlayerHornHonked` (`hornDetectRadius = 45f` m).
  - Also reacts if the player approaches within `approachDetectRadius = 22f` m and waits `patienceWaitDelay = 3.2f` seconds without honking.
  - Plays `mooBleatClip` (`mooVolume = 0.85f`, 3D spatial `minDistance = 3f`, `maxDistance = 60f`) and trots off the road (`trotSpeed = 2.6f m/s`, `turnSpeed = 160f deg/s`, `escapeOffset = (3.6, 0, 1.2)`).
  - Animates `headTransform`, `bodyTransform`, and `legTransforms` procedurally.
