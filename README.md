# AOC Modern Warfare (Android)

Android MOD source project for **Ages of Conflict: World War Simulator**.

## Target environment

- Game package: `com.JoySparkGames.AgesofConflict`
- Inspected game version: `4.5.2` / version code `111`
- Unity: `6000.3.8f1`
- Runtime: IL2CPP, Android ARM64-v8a
- Loader target: BepInEx Android Launcher `v1.0.0-ci.2` (exact assemblies still require verification against the installed launcher)

## Gameplay systems

1. Dynamic manpower aggregation across every country participating on a frontline.
2. Graph-based encirclement detection and escalating attrition for fully sealed pockets.
3. More gradual modern frontline operations influenced by supply, terrain, entrenchment and force ratios.
4. Improved country AI, kept separate from the read-only runtime probe until validated.

## Current integration status

- Core domain and simulation source has been imported into the integration branch.
- Game-independent Core compiles with .NET 10 in GitHub Actions.
- Core behavior tests pass 9/9.
- Android NDK r27c successfully builds the ARM64 read-only sidecar, IL2CPP export probe, and Unity main-thread library.
- All three native libraries are verified ELF64/AArch64 with 16 KiB PT_LOAD alignment.
- The 18 managed P/Invoke EntryPoints match the 18 exported ABI functions in the compiled read-only sidecar.
- A temporary CI artifact is produced under `aoc-modern-warfare-0.3.13-arm64-native-ci`.

See [0.3.13 status and remaining gates](docs/STATUS_0.3.13_CN.md) and [the APK native export audit](docs/APK_NATIVE_EXPORT_AUDIT_0.3.13.json).

## Important remaining work

This is **not yet an installable modpack**.

- HostProbe still needs to be compiled against the exact BepInEx Android Launcher `v1.0.0-ci.2` reference assemblies: `BepInEx.Core.dll`, `BepInEx.Unity.IL2CPP.dll`, `Il2CppInterop.Runtime.dll`, and `UnityEngine.CoreModule.dll`.
- No device log has yet confirmed plugin load, verified Unity main-thread registration, successful sidecar initialization, or a live GameData/TroopManager snapshot.
- The game snapshot currently discovers nation and war participants; it does not claim that the game exposes real per-country soldier manpower. TroopManager counters are visual object counts, not troop manpower.
- Encirclement simulation, casualty model and strategic AI are still Core logic. They are not yet connected to in-game map mutation or HUD.
- Runtime binding remains fail-closed: no game method calls and no game-state writes are enabled.

Keep IL2CPP access read-only until object roots, collection layouts, launcher compatibility and on-device snapshots are verified.
