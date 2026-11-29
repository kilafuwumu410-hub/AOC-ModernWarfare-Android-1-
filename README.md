# AOC Modern Warfare (Android)

Android MOD source project for Ages of Conflict: World War Simulator.

## Target environment
- Package: com.JoySparkGames.AgesofConflict
- Game: 4.5.2 / version code 111
- Unity: 6000.3.8f1
- Runtime: IL2CPP, Android ARM64-v8a
- User-reported loader: BepInEx Android Launcher v1.0.0-ci.2 (exact ABI compatibility remains unverified)

## Gameplay systems in development
1. Dynamic manpower aggregation across countries participating on a frontline.
2. Graph-based encirclement detection and sealed-pocket attrition.
3. Gradual frontline operations influenced by supply, terrain, entrenchment and force ratios.
4. Improved country AI.

## Current candidate — 0.3.18 SAFE MODE
The user confirmed 0.3.17 crashes before the main menu, while the original game reaches the menu when the MOD is disabled. 0.3.18 is a managed-only isolation package:
- HostProbe plugin version 0.3.18.0.
- No native .so is included in the safe-mode ZIP.
- Unity Update does not call the native runtime initializer.
- No .so staging/loading, no libil2cpp acquisition, and no live snapshot capture.
- Overlay displays SAFE_MODE_NATIVE_DISABLED.

## Build baseline
Earlier candidate CI verified Core .NET 10 Release build and 9/9 behavior tests, Android NDK r27c ARM64 native builds and 16 KiB LOAD alignment, 18 native ABI exports, and HostProbe compilation against a pinned public NextBep framework candidate. Those native artifacts are deliberately excluded from the 0.3.18 SAFE MODE ZIP.

## Documentation
- [0.3.18 safe-mode status](docs/STATUS_0.3.18_CN.md)
- [0.3.18 managed-only import instructions](docs/MODPACK_IMPORT_0.3.18_CN.md)
- [0.3.17 native loader history](docs/STATUS_0.3.17_CN.md)

## Remaining gates
- Corrected 0.3.18 CI build and package must pass.
- Candidate HostProbe uses a pinned public NextBep framework, not proven identical to the user's original v1.0.0-ci.2 assemblies.
- User must confirm the game reaches the main menu and the overlay displays SAFE_MODE_NATIVE_DISABLED.
- Only after stable managed-only startup should native loading be reintroduced behind a delayed/manual diagnostic gate.
- Live Nation/War snapshots, actual per-country manpower, encirclement behavior, AI and HUD integration remain incomplete.

CI success is not a phone runtime pass. The safe-mode build intentionally does not read live IL2CPP game data.
