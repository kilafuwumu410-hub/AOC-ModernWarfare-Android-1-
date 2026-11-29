# AOC Modern Warfare (Android)

Android MOD source project for **Ages of Conflict: World War Simulator**.

## Target environment

- Game package: `com.JoySparkGames.AgesofConflict`
- Inspected game version: 4.5.2 / version code 111
- Unity: 6000.3.8f1
- Runtime: IL2CPP, Android ARM64-v8a
- User-reported loader: BepInEx Android Launcher v1.0.0-ci.2 (exact assembly ABI compatibility remains a separate device test)

## Gameplay systems

1. Dynamic manpower aggregation across all countries participating on a frontline.
2. Graph-based encirclement detection and escalating attrition for sealed pockets.
3. More gradual frontline operations influenced by supply, terrain, entrenchment and force ratios.
4. Improved country AI.

## Current development status — 0.3.17 candidate

The user's device tests established:
- 0.3.14: plugin component loaded and Unity Update ran, but native sidecar loading from the shared plugin folder failed.
- 0.3.15: the AndroidJavaObject generic reflection used for app-cache discovery failed with MissingMethodException.
- 0.3.17 removes the AndroidJavaObject.Call reflection path entirely. It uses Unity's Application.temporaryCachePath from UnityEngine.CoreModule, requires the path to be under /data/ and to contain the target game package, performs a write/delete test, stages the sidecar there, and verifies SHA-256 before loading.

The candidate still requires a fresh CI build and a device retest before it can be considered fixed.

## Earlier verified baseline

- Core .NET 10 Release build and 9/9 behavior tests passed.
- Android NDK r27c built the ARM64 sidecar, IL2CPP export probe and Unity thread library.
- ELF64/AArch64 and 16 KiB LOAD alignment checks passed.
- The 18 managed P/Invoke entrypoints matched the sidecar exports.
- HostProbe/Core candidate DLLs compiled against a pinned public NextBep framework candidate and a candidate package was assembled.

These are baseline results from 0.3.14/0.3.15 CI, not yet the 0.3.17 result.

See [0.3.17 status](docs/STATUS_0.3.17_CN.md), [0.3.17 candidate import instructions](docs/MODPACK_IMPORT_0.3.17_CN.md), and [Unity IMGUI audit](docs/UNITY_IMGUI_MODULE_AUDIT_0.3.14.json).

## Remaining gates

- 0.3.17 CI build/package must complete successfully.
- The candidate HostProbe uses a pinned public NextBep framework build; it is not yet proven identical to the user's original Launcher v1.0.0-ci.2 assemblies.
- No device screenshot yet confirms that the 0.3.17 internal-cache path works or that the native runtime reaches READONLY_RUNTIME_READY.
- Nation/War participant discovery and TroopManager visual counters still need live snapshot validation; visual objects are not country manpower.
- Encirclement losses, casualty model and strategic AI remain Core simulation logic. They are not yet connected to in-game map mutation or HUD.
- Runtime stays read-only and fail-closed. No gameplay method calls, game-state writes, or AI orders are enabled.

Do not treat CI success as a phone runtime pass. Keep IL2CPP access read-only until launcher compatibility, object roots, collection layouts and on-device snapshots are verified.


## 0.3.17 build verification

The 0.3.17 CI build and candidate package passed all four jobs. Core behavior tests: 9/9. HostProbe candidate compile: PASS. Android NDK r27c ARM64 native build and 16 KiB ELF alignment: PASS. Candidate package CRC and manifest verification: PASS. [Verified build #46238391057](https://github.com/kilafuwumu410-hub/AOC-ModernWarfare-Android-1-/actions/runs/46238391057).

The Android internal-cache path and native dlopen still require the user's device retest; CI is not a phone runtime pass.
