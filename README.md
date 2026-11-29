# AOC Modern Warfare (Android)

Android MOD source project for **Ages of Conflict: World War Simulator**.

## Target environment

- Game package: `com.JoySparkGames.AgesofConflict`
- Inspected game version: 4.5.2 / version code 111
- Unity: 6000.3.8f1
- Runtime: IL2CPP, Android ARM64-v8a
- User-reported loader: BepInEx Android Launcher v1.0.0-ci.2 (exact assembly ABI compatibility remains a separate device test)

## Gameplay systems in development

1. Dynamic manpower aggregation across all countries participating on a frontline.
2. Graph-based encirclement detection and escalating attrition for sealed pockets.
3. More gradual frontline operations influenced by supply, terrain, entrenchment and force ratios.
4. Improved country AI.

## Current release candidate — 0.3.18 SAFE MODE

The user's device confirmed that 0.3.17 crashed before the main menu, while the original game launches normally when the MOD is disabled. This isolates the observed crash to the MOD startup path.

0.3.18 is a managed-only diagnostic isolation package:
- HostProbe plugin version: 0.3.18.0.
- Native sidecar is not included in the safe-mode ZIP.
- Unity Update does not call the native runtime initializer.
- No .so staging/loading, no libil2cpp acquisition, and no live snapshot capture.
- The game overlay displays SAFE_MODE_NATIVE_DISABLED.

This package is intended to verify plugin load and startup stability before reintroducing native loading in a separately controlled test.

## Build baseline

Earlier candidate CI successfully verified:
- Core .NET 10 Release build and 9/9 behavior tests.
- Android NDK r27c ARM64 native library build, ELF64/AArch64, and 16 KiB LOAD alignment.
- 18 native ABI exports.
- HostProbe candidate build against a pinned public NextBep framework candidate.

Those native artifacts are deliberately excluded from the 0.3.18 SAFE MODE package.

## Documentation

- [0.3.18 safe-mode status](docs/STATUS_0.3.18_CN.md)
- [0.3.18 candidate import instructions](docs/MODPACK_IMPORT_0.3.18_CN.md)
- [0.3.17 native loader history](docs/STATUS_0.3.17_CN.md)

## Remaining gates

- 0.3.18 CI must pass the updated source-contract, HostProbe build, and managed-only packaging checks.
- The candidate HostProbe uses a pinned public NextBep framework build; it is not proven identical to the user's original Launcher v1.0.0-ci.2 assemblies.
- The user must confirm 0.3.18 reaches the main menu and displays SAFE_MODE_NATIVE_DISABLED.
- Only after stable managed-only startup should native loading be reintroduced behind a delayed/manual diagnostic gate.
- Live Nation/War snapshot, actual per-country manpower, in-game encirclement behavior, AI, and HUD integration remain unverified and incomplete.

Do not treat CI success as a phone runtime pass. The safe-mode build intentionally does not read live IL2CPP game data.
