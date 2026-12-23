# Smooth movement

## What
Shorter, more controllable jumps, and eased camera for wall-run tilt and crouch.

## Why
Landing was hard to predict, the wall-run camera snapped, and crouching moved the view instantly.

## Changes
| Value | Before | After |
|---|---|---|
| `gravity` | 20 | 35 |
| `jumpSpeed`, `wallJumpUp` | 10 | 13.2 |
| `airAccel` | 40 | 80 |
| `wallRunGravityScale` | 0.25 | 0.15 |
| `grapplePull` | 40 | 55 |

- Values updated in `PlayerMov.cs`, `Player.prefab` and the scenes that override them.
- Air steering no longer adds speed above the larger of the current speed and the wish speed.
- `cameraTiltSpeed` replaced by `cameraTiltSmoothTime`; new `crouchSmoothTime`.
- `InverseDoor.doorGravity` removed: a door flips the player's current gravity strength.

## Known limits
- Jump height is unchanged, but a running jump covers about 23 m instead of 30 m. Level gaps were not measured.
- "Crashing into a wall keeps inertia" was **not reproduced**. A head-on flat wall stops the player.
  An edge below the player's center is rolled over (the capsule is a sphere) and keeps speed; this was left as is.
- The feel was not playtested.
