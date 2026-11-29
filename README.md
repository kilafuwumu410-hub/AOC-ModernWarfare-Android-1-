# AOC Modern Warfare (Android)

Android MOD source project for **Ages of Conflict: World War Simulator**.

## Target environment

- Game package: com.JoySparkGames.AgesofConflict
- Inspected game version: 4.5.2 / version code 111
- Unity: 6000.3.8f1
- Runtime: IL2CPP, Android ARM64-v8a
- User-reported loader: BepInEx Android Launcher v1.0.0-ci.2 (exact assembly compatibility is not yet verified)

## Gameplay systems

1. Dynamic manpower aggregation across every country participating on a frontline.
2. Graph-based encirclement detection and escalating attrition for fully sealed pockets.
3. More gradual modern frontline operations influenced by supply, terrain, entrenchment and force ratios.
4. Improved country AI, kept separate from the read-only runtime probe until validated.

## Current integration status

- Core domain and simulation source imported.
- Core .NET 10 Release build passed in GitHub Actions.
- Core behavior tests pass **9/9**. The 0.3.14 HostProbe adds an in-game read-only diagnostic overlay.
- Android NDK r27c builds three ARM64 libraries; each is ELF64/AArch64 with all PT_LOAD segments aligned to 16 KiB.
- The compiled read-only runtime exports all 18 managed P/Invoke entrypoints.
- HostProbe and Core DLLs compile successfully against a pinned public NextBep framework candidate; the CI uploaded a candidate artifact.
- A candidate ZIP modpack has been assembled using modpack.json and a plugins/ directory.

See [0.3.14 status and remaining gates](docs/STATUS_0.3.14_CN.md), [candidate import instructions](docs/MODPACK_IMPORT_0.3.14_CN.md), and [the APK native export audit](docs/APK_NATIVE_EXPORT_AUDIT_0.3.14.json).

## Important remaining work

This is not yet a device-verified release.

- The candidate HostProbe DLL has **not** been verified against the exact BepInEx Android Launcher v1.0.0-ci.2 assemblies on the user's phone. The successful candidate build used a pinned public NextBep source checkout and a temporary upstream-only detour API adaptation.
- No device log yet confirms PLUGIN_LOAD, UNITY_UPDATE_FIRST, READONLY_RUNTIME_READY, or [AOC-MW-LIVE-SNAPSHOT].
- The live reader attempts to discover nation/war participants and TroopManager visual counters. It does not claim to read actual soldier headcount per country; visual objects are not manpower.
- Encirclement attrition, casualties and strategic AI remain Core simulation logic. They are not yet connected to in-game map mutation or HUD.
- Runtime binding remains fail-closed: no gameplay method calls and no game-state writes are enabled.

Keep IL2CPP access read-only until launcher compatibility, object roots, collection layouts and on-device snapshots are verified.
