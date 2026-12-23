# CLAUDE.md — Unity_Movement

## Project

Titanfall-style movement platformer. Feel target: fast, fluid, momentum-preserving. Every mechanic must reinforce movement speed and player agency.

## CodeGraph

A `.codegraph/` index exists. Use `codegraph_explore` (MCP) or `codegraph explore "<query>"` (shell) BEFORE grep/Read when locating or understanding code.

## Documents

All feature work, bugfixes, and investigations get a Markdown file in `Documents/`. Name: `YYYY-MM-DD-<slug>.md`. Write it before closing the task, not after.

## Architecture

### Scripts (Assets/Scripts/)

| File | Role |
|------|------|
| `PlayerMov.cs` | CharacterController-based movement: walk, run, crouch, slide, double-jump, wall-run, coyote time, jump buffer |
| `Grappling.cs` | SpringJoint grapple; disables CharacterController while active, re-enables on release |
| `Slash.cs` | Katana swing via Animator + OverlapSphere hit detection |
| `TPGate.cs` | Trigger-based teleport with cooldown |
| `InverseDoor.cs` | Gravity-flipping trigger; sets `PlayerMov.gravity` and rotates the player |
| `Timer.cs` | MM:SS:ms HUD timer, stops on `finish` tag, saves best time to PlayerPrefs |

### Critical subsystem notes

- **CharacterController vs Rigidbody**: `Grappling.cs` currently disables CharacterController and forces physics via Rigidbody. This is a known tension point. Any grapple rewrite must keep one authoritative physics source — do not let both run simultaneously.
- **Gravity**: `PlayerMov.gravity` is a plain float applied manually (`moveDirection.y -= gravity * Time.deltaTime`). `InverseDoor` mutates it directly to flip gravity. Sidewall walking (Left/Right) sets it to 0 — noted as a shortcut that needs X-axis gravity support to feel correct.
- **Wall run**: Detected by tag collision (`wall_x` / `wall_z`). Two separate axes because CharacterController collision normals aren't used — the tag encodes the axis.

### Tags (hardcoded in scripts — audit all scripts before renaming)

`floor`, `wall_x`, `wall_z`, `inverse_floor`, `finish`, `Player`

## Rules

### Code

1. No mechanic may fight another for physics authority. If a proposed change creates a conflict (e.g., Rigidbody + CharacterController both active), fix the conflict first — propose the architecture change to the user before implementing.
2. Prefer momentum-preserving solutions. Never cap speed silently; if a speed limit is needed, make it a named public field.
3. All magic numbers that affect feel (speeds, timings, radii, forces) go in named `const` or `public` fields. Never bury a tuning value inside a method.
4. Tags are global state. Any rename requires grepping all scripts. Propose a tag change with a full impact list.
5. `GameObject.Find()` at runtime (non-Start) is banned. Cache in `Start()` or `Awake()`.

### Unity conventions

- `Start()` for cache/init, `Update()` for input + logic, physics in `FixedUpdate()` only when using Rigidbody.
- Prefer `CompareTag()` over `== "tag"` (already mixed in codebase — fix on touch).
- Scene improvements are welcome. Propose them; don't silently restructure.

### Documentation

Every PR-equivalent task (feature, bugfix, investigation) gets `Documents/YYYY-MM-DD-<slug>.md`. Minimum sections: **What**, **Why**, **Changes**, **Known limits**.

## Git naming

### Branches

`<type>/<slug>`, for example `feat/pause-menu` or `fix/gameplay-review`.

- `type`: `feat`, `fix`, `refactor`, `test`, `docs` or `chore`.
- `slug`: lowercase kebab-case, 2 to 5 words, naming the change. No author or tool names.
- `main` and `develop` are the only branches without a type.
- Rename a generated branch name (such as a worktree default) before the first push.

### Commits

`<type>: <summary>`, with the same types, imperative mood, lowercase, no final period.
