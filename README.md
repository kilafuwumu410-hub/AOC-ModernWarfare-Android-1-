# AOC Modern Warfare (Android)

Android MOD source project for Ages of Conflict: World War Simulator.

## Target environment
- Package: `com.JoySparkGames.AgesofConflict`
- Game: 4.5.2 / version code 111
- Unity: 6000.3.8f1
- Runtime: IL2CPP, Android ARM64-v8a
- User-reported loader: BepInEx Android Launcher v1.0.0-ci.2 (exact ABI compatibility remains unverified)

## Current candidate — 0.3.19 MANAGED BASELINE
This is the next minimal startup-verification candidate:
- One BepInEx HostProbe DLL only.
- No Core DLL dependency in the plugin package.
- No native .so / .dylib.
- No IL2CPP runtime bridge or native library resolver calls.
- No worker thread, no file trace, and no gameplay writes.
- Overlay shows plugin state, Unity Update status, frame count and update count.

0.3.19 is still a candidate build. CI compilation is not a device runtime pass. Device acceptance requires the game to enter the main menu and keep updating without a crash.

## Next-stage goals

1. Confirm managed startup stability using 0.3.19: plugin load, Unity Update, overlay, sustained menu/gameplay session and repeated relaunch.
2. Restore native loading only in a separate, disabled-by-default, manual/delayed diagnostic build. Do not re-enable it in the startup baseline.
3. Read and validate actual Nation / War / TroopManager / map data from the running game.
4. Convert live participants and troop data into per-front manpower summaries. Do not treat troop-render object counts as actual soldier headcount.
5. Build the actual territory adjacency/ownership graph, detect fully sealed pockets, and verify pocket membership visually.
6. Only after all read paths are validated, investigate a narrowly scoped gameplay integration for manpower attrition and pocket elimination. The current native bridge is read-only; simulation code alone does not change the game.

## Existing gameplay-independent logic
The Core project contains prototypes for:
- Multi-country frontline manpower aggregation.
- Reserve/active manpower simulation.
- Graph-based encirclement detection.
- Sealed-pocket attrition and frontline evaluation.

These are unit-tested logic components, not yet proof of in-game integration.

## Documentation
- [0.3.19 managed baseline status](docs/STATUS_0.3.19_CN.md)
- [0.3.19 import and device acceptance](docs/MODPACK_IMPORT_0.3.19_CN.md)
- [Runtime integration roadmap](docs/ROADMAP_RUNTIME_INTEGRATION_CN.md)
- [0.3.18 safe-mode baseline history](docs/STATUS_0.3.18_CN.md)
