# 2026-12-23 — InverseDoor / Grappling Physics Authority Conflict

## What
`InverseDoor.inverse()` unconditionally called `controller.enabled = true` after applying the inversion transform. If the player was grappling, `Grappling.StartGrapple()` had already disabled the CharacterController so the Rigidbody could own physics. InverseDoor's unconditional re-enable put both CC and Rigidbody active simultaneously.

## Why
CharacterController and Rigidbody must not both be enabled on the same GameObject — they fight for position authority. Symptoms: jittery teleport, physics explosion, or player getting stuck on inversion while grappling.

## Changes
- `InverseDoor.cs` line 44–75: captured `ccWasEnabled = controller.enabled` before disabling, then restored to that value instead of always `true`.

## Known limits
- If a player grapples through an InverseDoor trigger zone (entering and exiting while the hook is live), the gravity and rotation mutations still apply via `PlayerMov.gravity` and `transform.rotation`. The Rigidbody may partially resist the rotation until grapple is released, so the inversion may appear delayed or jittery mid-swing. Full fix requires InverseDoor to defer its transform mutations until after grapple ends, which is not implemented here.
