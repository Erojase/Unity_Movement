# Pause menu

## What
Esc opens a pause menu: resume, restart level, level select, quit, and these options.

- Controls: two slots per action (Forward, Back, Left, Right, Jump, Run, Crouch, Attack, Grapple). Keyboard, mouse and gamepad buttons.
- Mouse and camera: sensitivity, invert Y, field of view (50 to 110, vertical), wall-run tilt.
- Video: fullscreen, resolution, quality, VSync, FPS limit.
- Audio: master volume.

## Why
Keys, sensitivity and camera were hardcoded, and there was no way to pause.

## Changes
- `Assets/Scripts/UI/Settings.cs`: options and key bindings, saved as JSON in the `settings` PlayerPrefs key.
- `Assets/Scripts/UI/PauseMenu.cs`: IMGUI menu. It creates itself at runtime, so no scene or prefab changed.
- `PlayerMov`, `Grappling`, `Slash` read the bindings and ignore input while the menu is open.
- `Grappling` releases when the key is no longer held, so a release during pause is not lost.
- `PlayerMov.sensitivity` is now multiplied by the menu sensitivity.
- Tests: `SettingsTests` (EditMode), `PauseMenuTests` (PlayMode).

## Known limits
- Esc is fixed and cannot be rebound, so the menu is always reachable.
- Gamepad sticks no longer move the player (the old `Horizontal`/`Vertical` axes are not used), and capture accepts no stick or scroll wheel.
- IMGUI has a plain look and no keyboard or gamepad navigation of the menu.
- A click while the menu is closed still locks the cursor, whatever Attack is bound to.
