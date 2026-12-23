# Fix Everything Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Fix every finding in the gameplay review and keep momentum through all movement.

**Architecture:** `PlayerMov` owns one `velocity` vector, and the CharacterController is the only physics authority. The player Rigidbody and CapsuleCollider are removed, walls are found with casts, and the grapple feeds the same velocity. Movement math lives in pure functions so it can be tested without input.

**Tech Stack:** Unity 6000.3.9f1, C#, Unity Test Framework 1.6.0, MCP Unity, legacy Input Manager.

**Spec:** `Documents/2026-12-23-gameplay-review.md`

## Global Constraints

- One physics authority. Never leave a Rigidbody and CharacterController both on the player.
- No silent speed cap: the limit is the public field `maxSpeed`.
- All feel values are `public` or `const` fields.
- Do not rename tags: `floor`, `wall_x`, `wall_z`, `inverse_floor`, `finish`, `Player`.
- Use `CompareTag()`. No `GameObject.Find()` outside `Start()`/`Awake()`.
- Work on branch `fix/gameplay-review`, one commit per task. No push.

## How to run in parallel

All agents share one working tree, because one Unity Editor is connected. Parallel agents edit only their listed files and do **not** run Unity, compile or commit. After each wave the controller recompiles (`recompile_scripts`), runs tests (`run_tests`, EditMode and PlayMode), sends failures back to the owning agent, and commits one commit per task.

| Wave | Tasks | Mode |
|------|-------|------|
| 0 | 0 Test setup | serial |
| 1 | 1 Movement math, 2 Katana, 3 Gate and timer, 4 Build | 4 agents in parallel |
| 2 | 5 PlayerMov, 6 Grapple, 7 Gravity door | 3 agents in parallel |
| 3 | 8 Prefab and scene | serial (one Editor) |
| 4 | 9 Verify, review, document | serial |

## Review Focus

- Low frame rate (20 FPS) and high (240 FPS): jump height, friction and slide distance stay within 5%.
- Releasing Shift or Ctrl in any order: no stuck run speed, no drifting player scale.
- Respawn during grapple, slide or inverted gravity: velocity, rope, gravity and rotation all reset.
- Grapple aimed at a trigger (gate, door, finish): no attach.
- Clicking repeatedly during a swing: katana returns to its rest pose.

---

### Task 0: Test setup

**Files:** Create `Assets/Scripts/Game.asmdef` (references `UnityEngine.UI`), `Assets/Tests/EditMode/EditModeTests.asmdef`, `Assets/Tests/PlayMode/PlayModeTests.asmdef` (both reference `Game`). Modify `Slash.cs`, `InverseDoor.cs`.

- [ ] Create branch `fix/gameplay-review`.
- [ ] Add the asmdefs. Delete the unused `using Unity.VisualScripting;` lines.
- [ ] Recompile. Expected: only errors from `AbstergoMenu`/`DBConnector` if any; if so, run Task 4 before committing.

### Task 1: Movement math

**Files:** Create `Assets/Scripts/Movement/MovementMath.cs`, `Assets/Tests/EditMode/MovementMathTests.cs`.

**Produces:** `public static class MovementMath`, all horizontal inputs have `y = 0`:
- `Vector3 Accelerate(Vector3 vel, Vector3 wishDir, float wishSpeed, float accel, float dt)`: adds speed along `wishDir` only, up to `wishSpeed`; never reduces speed.
- `Vector3 Decelerate(Vector3 vel, float targetSpeed, float decel, float dt)`: moves magnitude toward `targetSpeed`, never below it, never raises it.
- `Vector3 Rope(Vector3 vel, Vector3 toAnchor, float ropeLength, float pull, float dt)`: pulls toward the anchor; beyond `ropeLength` removes outward velocity and keeps tangential velocity.

- [ ] Write tests: `Accelerate_KeepsOverspeed` (vel 45, wish 30, result 45), `Accelerate_StopsAtWishSpeed`, `Decelerate_NeverBelowTarget`, `Decelerate_SameResultAt20And240Fps` (within 5%), `Rope_RemovesOutwardKeepsTangent`.
- [ ] Implement.

### Task 2: Katana

**Files:** Modify `Assets/Scripts/Movement/Slash.cs`. Create `Assets/Tests/PlayMode/SlashTests.cs`.

**Produces:** `public void Swing()`; public fields `swingDuration = 0.6f`, `hitRadius = 1.5f`, `hitImpulse = 500f`, `Transform katana`.

- [ ] Tests: `Swing_RestoresLocalPose_WhenParentMoves`, `Swing_WhileSwinging_IsIgnored`, `Swing_HitsEachBodyOnce`.
- [ ] Save and restore **local** pose. Restart the clip with `animator.Play(0, 0, 0f)`.
- [ ] Check for hits every frame of the swing, skipping own colliders.

### Task 3: Gate and timer

**Files:** Modify `TPGate.cs`, `Utils/Timer.cs`. Create `Assets/Tests/PlayMode/GateTimerTests.cs`.

**Produces:**
- `TPGate`: `public float exitYaw` replaces `facingExit`; `public float cooldown = 2f`; keeps `Teleport`.
- `Timer`: `public Text label`; `public float Elapsed`; `public bool Running`; `public void ResetRun()`; `public static string Format(float seconds)` as `MM:SS:cc`.

- [ ] Tests: `Format_61point5_Is_01_01_50`, `Finish_StopsAndSavesBestTime`, `ResetRun_RestartsFinishedTimer`, `Gate_MovesPlayerTaggedObjectAndSetsYaw`. Tests restore the previous `bestTime` PlayerPrefs value.
- [ ] Implement. Call `PlayerPrefs.Save()`. A missing `label` logs one error and does not throw every frame.

### Task 4: Player build

**Files:** Move `Utils/AbstergoMenu.cs` to `Assets/Scripts/Editor/AbstergoMenu.cs` (with its `.meta`), add `Editor/Game.Editor.asmdef` (Editor only, references `Game`). Modify `DB/DBConnector.cs`. Create `Assets/Tests/EditMode/PlayerCompileTests.cs`. Modify `ProjectSettings/EditorBuildSettings.asset` in Task 8.

**Produces:** `public DBConnector(string apiUrl)`.

- [ ] Test `PlayerScripts_Compile` using `PlayerBuildInterface.CompilePlayerScripts` for the active target; assert assemblies are produced.
- [ ] Implement. `DBConnector` errors use `Debug.LogError`. Never log or print the URL from `DBConfig.json`.

### Task 5: PlayerMov rewrite

**Files:** Modify `Movement/PlayerMov.cs`. Create `Assets/Tests/PlayMode/PlayerMovTests.cs`.

**Consumes:** `MovementMath`, `Timer.ResetRun()`.

**Produces:**
- `public struct MoveInput { Vector2 move; bool jumpPressed, jumpHeld, runHeld, crouchHeld; }`
- `public void Tick(MoveInput input, float dt)`; `Update()` only reads input and calls it.
- `public Vector3 velocity`; `public float gravity`; `public bool IsGrounded`, `IsSliding`, `IsWallRunning`.
- `public void StartGrapple(Vector3 anchor)`, `public void StopGrapple()`, `public void Respawn()`.

**Values** (starting points, tune by play): `walkSpeed 15`, `runSpeed 30`, `slideBoost 45`, `maxSpeed 60`, `jumpSpeed 10`, `gravity 20`, `groundAccel 150`, `airAccel 40`, `stopDecel 120`, `overspeedDecel 20`, `slideDecel 15`, `wallRunGravityScale 0.25`, `wallJumpUp 10`, `wallJumpAway 12`, `jumpCutGravityScale 2`, `grapplePull 40`, `coyoteTime 0.1`, `jumpBuffer 0.1`, `wallCheckDistance 0.3`, `cameraTilt 10`.

- [ ] Tests: `Landing_KeepsHorizontalSpeed`, `WallContact_KeepsSpeedAlongWall`, `Slide_EntrySpeedNotReducedOnFirstFrame`, `ReleaseShiftWhileCrouched_ReturnsToWalk`, `DoubleJump_NoInput_KeepsSpeed`, `WalkOffLedge_AllowsOneAirJump`, `Ceiling_ZeroesUpwardVelocity`, `WallJump_AppliesOnce`, `InvertedGravity_GroundedOnCeiling_JumpsDown`, `JumpHeight_SameAt20And240Fps`, `Respawn_ClearsAllState`.
- [ ] Implement:
  - Walls: cast left and right, accept `wall_x`/`wall_z` tags, use `hit.normal` for wall jump direction and camera tilt side.
  - Grounded: `CollisionFlags.Below`, or `Above` when `gravity < 0`.
  - Landing frame applies no deceleration. One air jump, reset on ground or wall.
  - Respawn disables the controller while moving the transform.
  - Delete all `OnCollision*` methods and `forceWalk`.
  - Crouch sets absolute scale from the value cached in `Start()`.

### Task 6: Grapple

**Files:** Modify `Movement/Grappling.cs`. Create `Assets/Tests/PlayMode/GrappleTests.cs`.

**Consumes:** `PlayerMov.StartGrapple/StopGrapple`. **Produces:** `public bool TryAttach()`, `public void Release()`; `public float range = 30f`.

- [ ] Tests: `Attach_MovesPlayerTowardAnchor`, `Release_KeepsVelocity`, `Attach_IgnoresTriggers`, `Attach_DoesNotAddComponentsToTarget`.
- [ ] Implement with `QueryTriggerInteraction.Ignore`. Remove the SpringJoint, Rigidbody and controller disabling. Reuse one `LineRenderer`.

### Task 7: Gravity door

**Files:** Modify `Scene/InverseDoor.cs`. Create `Assets/Tests/PlayMode/InverseDoorTests.cs`.

**Consumes:** `PlayerMov.gravity`, `PlayerMov.velocity`.

- [ ] Tests: `UpDoor_NegatesGravityAndRolls180`, `DownDoor_RestoresGravity`.
- [ ] Keep horizontal velocity through the door. Put offsets and gravity `20` in public fields. `Left`/`Right` log a "not supported" warning and do nothing.

### Task 8: Prefab and scene (one agent, Unity MCP)

**Files:** `Player.prefab`, `SandBox.unity`, `EditorBuildSettings.asset`, `KatanaAttack` setup.

- [ ] Remove the player Rigidbody and CapsuleCollider. Tag the player `Player`.
- [ ] Turn the camera's local yaw from 180 to 0 (mirror its local Z), and add 180 to the player's yaw, so speeds are positive and the view is unchanged.
- [ ] Set every new `PlayerMov` field to the Task 5 values (old serialized values override script defaults).
- [ ] Remove the katana `Animation` component. Confirm the Animator plays `KatanaAttack`.
- [ ] Set the gate's `exitYaw`. Add `Tiempo` text, attach `Timer`, place a `finish` object with a trigger.
- [ ] Add `SandBox` to build settings. Save. Enter play mode; expected: no console errors or warnings.

Stop and report if a step cannot be done through MCP. Do not hand-edit scene YAML without asking.

### Task 9: Verify, review, document

- [ ] Recompile and run all tests. Expected: 0 failures.
- [ ] Fresh reviewer agent checks the branch diff against the review document; fix findings.
- [ ] Update `CLAUDE.md` (script table, physics notes) and write `Documents/YYYY-MM-DD-gameplay-fixes.md` (**What**, **Why**, **Changes**, **Known limits**).
- [ ] You playtest: run, slide hop, wall run both sides, wall jump, grapple swing, gravity door, gate, katana, finish.

## Not covered

- Sideways gravity (`Left`/`Right`): the CharacterController capsule is always world-vertical. No such door is in the scene.
- Lighting, art, performance and level layout.
