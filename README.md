# AOC Modern Warfare (Android)

Android mod source project for **Ages of Conflict: World War Simulator**.

## Target environment

- Game package: `com.JoySparkGames.AgesofConflict`
- Inspected game version: `4.5.2` / version code `111`
- Unity: `6000.3.8f1`
- Runtime: IL2CPP, Android ARM64-v8a
- Loader target: BepInEx Android Launcher `v1.0.0-ci.2` (exact assemblies still require validation against the installed launcher)

## Gameplay systems

1. Dynamic manpower aggregation across every country participating on a frontline.
2. Graph-based encirclement detection and escalating attrition for fully sealed pockets.
3. More gradual modern frontline operations influenced by supply, terrain, entrenchment and force ratios.
4. Improved country AI, kept separate from the read-only runtime probe until validated.

## Current source status

- Source release inspected: **0.3.13 (APK native contract verified)**.
- This branch now contains the game-independent Core project subset: domain models, frontline manpower aggregation, manpower simulation, encirclement detection and frontline operations engine.
- The static frontline source contract check passes 7/7. A GitHub Actions workflow runs the same check on pushes and pull requests.
- The 0.3.13 target APK audit confirms ELF64/AArch64, four 16 KiB-aligned LOAD segments, and all 42 required IL2CPP exports present.

See [0.3.13 status](docs/STATUS_0.3.13_CN.md) and [the native export audit](docs/APK_NATIVE_EXPORT_AUDIT_0.3.13.json).

## Runtime safety and remaining work

The complete HostProbe / IL2CPP adapter / native sidecar source set is not yet fully imported into this GitHub branch. The project is not currently a compiled or installable modpack.

A device build still needs .NET 10 SDK, Android NDK r27c+, and the exact BepInEx Core / Unity IL2CPP / Il2CppInterop / UnityEngine reference assemblies compatible with the installed launcher. Do not assume IL2CPP field offsets or method signatures from names alone. Keep game access read-only until object roots, collection layouts and Unity main-thread execution are verified.

No real-device `READONLY_RUNTIME_READY` or live snapshot log has been recorded yet.
