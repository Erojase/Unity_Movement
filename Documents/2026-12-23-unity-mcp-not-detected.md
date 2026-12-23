# Unity MCP not detected by Claude Code

## What

Claude Code had no Unity tools in this project, although Unity was running and listening on port 8090.

## Why

- The `unity` server entry was in `~/.claude/settings.json`. Claude Code does not load MCP servers from that file.
- That entry also pointed to `mcp-unity-server/dist/index.js` in the npx cache, which does not exist.

## Changes

Registered the server shipped inside the Unity package, at local scope (`~/.claude.json`, this project only):

```bash
claude mcp add unity -- node "<project>/Library/PackageCache/com.gamelovers.mcp-unity@d572dc88f1b9/Server~/build/index.js"
```

`claude mcp get unity` reports `Connected`. No repository code changed.

## Known limits

- The path contains the package hash. After a package update, run `claude mcp remove unity -s local` and add it again with the new path.
- Verified 2026-12-23: the Unity tools appear, and `get_scene_info` returned the active scene `SandBox` from the Editor. Write operations were not tested.
- The unused entry in `~/.claude/settings.json` is still there.
