# AOC Modern Warfare (Android)

Android MOD source project for **Ages of Conflict: World War Simulator**.

## Target environment

- Game package: com.JoySparkGames.AgesofConflict
- Inspected game version: 4.5.2 / version code 111
- Unity: 6000.3.8f1
- Runtime: IL2CPP, Android ARM64-v8a
- User-reported loader: BepInEx Android Launcher v1.0.0-ci.2 (exact assembly ABI compatibility remains unverified)

## Gameplay systems

1. Dynamic manpower aggregation across every country participating on a frontline.
2. Graph-based encirclement detection and escalating attrition for fully sealed pockets.
3. More gradual modern frontline operations influenced by supply, terrain, entrenchment and force ratios.
4. Improved country AI, kept separate from the read-only runtime probe until validated.

## Current integration status — 0.3.16 candidate

- Core .NET 10 Release build passed.
- Core behavior tests pass 9/9.
- Android NDK r27c built three ARM64 native libraries; all are ELF64/AArch64 and all PT_LOAD segments are 16 KiB aligned.
- All 18 managed P/Invoke EntryPoints match the native sidecar exports.
- HostProbe/Core candidate DLLs compiled against a pinned public NextBep framework candidate.
- CI assembled the candidate modpack with modpack.json and the plugins/ directory.
- HostProbe includes an in-game read-only diagnostics overlay. UnityEngine.GUI is resolved by reflection at runtime; the target APK metadata contains UnityEngine.IMGUIModule.dll and UnityEngine.GUI.

Full successful CI run: [0.3.16 build and package](https://github.com/kilafuwumu410-hub/AOC-ModernWarfare-Android-1-/actions/runs/46235092751).

See [0.3.16 status and remaining device gates](docs/STATUS_0.3.16_CN.md), [candidate import instructions](docs/MODPACK_IMPORT_0.3.16_CN.md), [APK native export audit](docs/APK_NATIVE_EXPORT_AUDIT_0.3.13.json), and [Unity IMGUI metadata audit](docs/UNITY_IMGUI_MODULE_AUDIT_0.3.16.json).

## Important remaining work

This is not yet a device-verified release.

- The candidate HostProbe DLL has not been verified against the exact BepInEx Android Launcher v1.0.0-ci.2 assemblies on the user's phone. The successful build uses a pinned public NextBep source checkout and a temporary upstream-only detour API adaptation.
- No device screenshot confirms that PLUGIN_LOAD, Unity Update, READONLY_RUNTIME_READY or live GameData/TroopManager snapshot paths actually run.
- The live reader attempts to discover Nation/War participants and TroopManager visual counters. It does not claim to read actual soldier headcount per country; visual objects are not manpower.
- Encirclement attrition, casualties and strategic AI remain Core simulation logic. They are not yet connected to in-game map mutation or HUD.
- Runtime binding remains fail-closed: no gameplay method calls and no game-state writes are enabled.

Keep IL2CPP access read-only until launcher compatibility, object roots, collection layouts and on-device snapshots are verified.


## 0.3.16 native loading fix

The 0.3.16 device screenshot confirmed the HostProbe plugin and Unity Update work, but the runtime failed while loading the sidecar from the Launcher plugin folder under shared storage. 0.3.16 now stages the ARM64 .so into the app-private Android code-cache directory (obtained from UnityPlayer.currentActivity.getCodeCacheDir(), with getCacheDir() fallback), verifies SHA-256, and only then calls NativeLibrary.Load. It refuses to dlopen directly from shared storage. This is a targeted fix candidate; it still requires on-device validation.


## 0.3.16 native loading fix

The user's 0.3.14 device screenshot confirmed HostProbe and Unity Update work, but the native sidecar failed to load from the Launcher plugin folder under shared storage. 0.3.16 stages the ARM64 sidecar into the app-private Android code-cache directory obtained through UnityPlayer.currentActivity.getCodeCacheDir() (getCacheDir() fallback), verifies SHA-256, and loads only the staged private copy. This is a targeted candidate fix and still requires device validation.
