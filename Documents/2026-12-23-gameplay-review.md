# Gameplay and project review

## What

Review of the scripts, `SandBox.unity` and `Player.prefab`, to check that each mechanic works as intended.

## Why

The target is fast, fluid, momentum-preserving movement. Several features do not work at all, and others remove momentum.

## Method

- Read all gameplay scripts.
- Parsed the scene and prefab files.
- Inspected the live `Player` through Unity MCP and entered play mode once. The only console message seen was the katana clip warning.
- No keyboard or mouse input was simulated. **Runtime behaviour below comes from code and configuration, not from playing.**

## Changes

None to code or scenes. Findings only.

### Broken features

| # | Finding | Cause | Fix |
|---|---------|-------|-----|
| 1 | Grapple cannot pull the player. It freezes movement while held. | The player Rigidbody has `FreezeAll` constraints, and `Grappling.cs` disables the CharacterController. | Drive the grapple pull through `PlayerMov` velocity on the CharacterController. |
| 2 | Downward slam after releasing the grapple (expected from code). | `PlayerMov` keeps adding gravity to `moveDirection.y` while the controller is disabled. | Solved by fix 1. |
| 3 | Teleport gate never fires. | `TPGate` requires the `Player` tag; the player is `Untagged`. | Tag the prefab `Player`. |
| 4 | Gate exit rotation is invalid. | `facingExit` is `(0,0,0,0)` in the scene. | Store a yaw angle, or set a valid rotation. Do this together with fix 3. |
| 5 | No timer and no finish. | `Timer.cs` is attached to nothing, and there is no `Tiempo` text or `finish` object in the scene. | Add HUD text and a finish trigger, and attach `Timer`. |
| 6 | Katana jumps back to an old world position after a swing made while moving. | `Slash` saves and restores the world position. | Save and restore local position and rotation. |
| 7 | Katana swing clip logs a warning. | A legacy `Animation` component holds a non-legacy clip, next to the `Animator`. | Remove the `Animation` component. |
| 8 | Katana hits have little or no effect. | The Rigidbodies seen in the scene are kinematic or constrained. Hits are only detected at swing start. | Define what a hit should do, then detect over the swing. |
| 9 | A player build should fail to compile. | `AbstergoMenu.cs` uses `UnityEditor` outside an `Editor` folder. No build was run. | Move it to `Scripts/Editor`. `DBConnector` depends on it and needs a runtime config source. |
| 10 | Build settings list no scenes. | `m_Scenes: []` | Add `SandBox`. |

### Movement feel

| Finding | Where |
|---------|-------|
| Ground velocity is overwritten from input every frame, so landing discards all momentum. | `Moves()` |
| Touching a wall cuts velocity on that axis to 25%. | `OnCollisionEnter` |
| Slide decays to zero in 0.6 s instead of carrying speed. | `Moves()` |
| Releasing Shift while crouched leaves run speed on. | `Moves()` |
| Double jump with no input removes all horizontal speed. | `DoubleJump()` |
| Walking off a ledge gives no double jump. | `jumping` flag |
| Jump cut (`*= 0.85` per frame) depends on frame rate. | `Moves()` |
| Hitting a ceiling does not zero upward velocity. | `Moves()` |
| Jump count resets only on `floor` or wall tags; most boxes in the scene are `Untagged`. | `OnCollisionEnter` |
| Wall jump multiplies speed by -1.5 on each physics step while Space is held. | `WallRunX/Z` |
| Wall camera tilt depends on the wall axis, not on the side the wall is on. | `WallRunX/Z` |
| Respawn keeps velocity, and assigning the position with the controller enabled may be overridden. | `Fall()` |
| `m_speed` is `-3`, cancelling the camera's 180° turn on the player. | `Player.prefab` |

### Structure

- Wall detection depends on a second collider (capsule radius 0.6) and a frozen Rigidbody beside the CharacterController (radius 0.5). Removing the Rigidbody without replacing detection with `OnControllerColliderHit` or casts would break wall run.
- `CharacterController.isGrounded` only detects ground below in world space, so inverted gravity has no real grounded state.
- Only one gravity door (`Down`) and one `inverse_floor` object exist in the scene.
- Feel values are buried in methods (`*5`, `*3`, `0.85`, `10`, grapple spring values), against project rule 3.

## Suggested order

1. Small fixes: 3, 4, 6, 7, 9, 10, and the Shift release bug.
2. Movement rewrite around one persistent velocity vector: ground acceleration and friction, air control, momentum-keeping slide and wall run. Fix the player orientation so speed is positive.
3. Grapple on that velocity, then remove the Rigidbody and second collider.
4. Timer and finish, then level layout.

Step 2 changes how the game feels and step 3 changes physics authority, so both need approval first.

## Known limits

- Wall run, wall jump, slide, gravity flip and katana hits were not played.
- Lighting, art, performance and level design were not reviewed.
