# Gameplay fixes

## What

Fixes for the findings in `2026-12-23-gameplay-review.md`, on branch `fix/gameplay-review`. Plan: `2026-12-23-fix-everything-plan.md`.

## Why

Several features did not work, and movement lost momentum on landing, wall contact and slide.

## Changes

- **Movement:** one `velocity` vector driven through the CharacterController. The player Rigidbody and second collider are gone. Walls are found with casts.
- **Grapple:** pulls through that velocity. The component was also disabled in every scene; it is now enabled.
- **Gate, gravity door:** the gate fires, turns momentum with the exit and releases the grapple. The door releases the grapple too.
- **Katana:** keeps its local pose, detects hits through the whole swing, and knocks back `Enemy` in `SandBox`.
- **Timer and finish:** added to `SandBox`, wired in `SpeedTest`.
- **Input:** the first click locks the cursor, Escape unlocks it.
- **Build:** editor code moved to `Scripts/Editor`; all 8 scenes are in build settings.
- **Scenes:** all 8 migrated. The player was turned 180 degrees so speeds are positive, and `KatanaAttack.anim` was mirrored to match.
- **Tests:** 9 EditMode and 56 PlayMode tests passed on the last run.

## Corrections to the review

The review read only `SandBox` because a file listing was cut off. There are 8 scenes, and `SpeedTest` already had a timer and a finish. The review also missed that `Grappling` was disabled.

## Known limits

- No one has played the game with real input. All feel values are first guesses.
- `SandBox` has only a `Down` gravity door, so inverted gravity cannot be reached there.
- Sideways gravity is not supported.
- The finish position in `SandBox` (20 units past the gate exit) is a placeholder.
- A wall built from two adjacent boxes can be climbed by alternating between them.
- Walls straight ahead give no wall jump; only left and right are checked.
- Mouse look still turns the player while the cursor is unlocked.
- Uncrouching at a ledge or ceiling edge can shift the player up to 0.33 per axis.
- `h1` and `modoOleadas` have respawn points far from the player start (unchanged).
- No full player build was run; only the player script compile is tested.
- A temporary test runner was used because the Unity MCP test tool times out after 10 s. It was deleted afterwards.
