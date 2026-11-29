# AOC Modern Warfare (Android)

Android MOD source project for Ages of Conflict: World War Simulator.

## Target environment
- Package: `com.JoySparkGames.AgesofConflict`
- Game: 4.5.2 / version code 111
- Unity: 6000.3.8f1
- Runtime: IL2CPP, Android ARM64-v8a
- User-reported loader: BepInEx Android Launcher v1.0.0-ci.2 (exact ABI compatibility remains unverified)

## 0.3.19 managed baseline — user-reported launch success

The user has confirmed that the 0.3.19 managed-only plugin can enter the game and be played. This confirms the basic managed plugin path on the target device. A full 10-minute soak and repeated cold-start checklist has not been separately recorded.

The 0.3.19 fallback package remains available in the conversation assets. Keep it for recovery.

## Current development candidate — 0.3.21 MANUAL LIVE DIAGNOSTIC

This branch adds a separate opt-in diagnostic candidate:

- One managed HostProbe plugin plus the game-independent Core assembly.
- Android ARM64 `libaoc_readonly_runtime.so` sidecar.
- Native loading is OFF during plugin Load / Awake / Update.
- Native loading starts only after the player presses the in-game `START READ-ONLY DIAGNOSTIC` button.
- Failed initialization is not retried in the same process.
- `REFRESH GAME DATA` reads Nation / War / TroopManager summaries without scanning the whole map.
- `SCAN MAP GRAPH` explicitly requests the expensive LandTile topology scan.
- No game-state write API or gameplay mutation is included.

The candidate is CI-gated and has not yet been phone-tested. A native segmentation fault can terminate the game process, even though activation is manual.

## Runtime evidence and remaining gameplay work

The 4.5.2 static metadata audit identified the Nation / War / GameData / LandTile / TroopManager / WarBorder classes.

- 0.3.20 source code adds a read-only territory graph and conservative encirclement-candidate detector.
- Per-war participant lists and raw `combatEfficiency` scores can be aggregated by side. CE is a score, **not verified soldier headcount**.
- `TroopManager.unitsCount` / `marchersCount` are global visual-object counters, not per-country troop numbers.
- Runtime type inspection of `WarBorder.unitsByTile` is the next evidence needed to decide whether it represents per-tile visual group counts.
- The largest-connected-land-component exclusion is only a temporary diagnostic heuristic, not a validated capital / supply network.

The gameplay layer remains incomplete:
- No verified real troop/manpower source has been found yet.
- No live front manpower HUD has been validated on device.
- No encirclement attrition or unit elimination is written into the game.
- No AI behavior or frontline movement has been changed in the running game.

Do not call the mod fully gameplay-integrated until a real test save confirms live values and game-side changes survive save/reload.

## Documentation
- [0.3.21 manual live diagnostic status](docs/STATUS_0.3.21_CN.md)
- [0.3.21 import instructions](docs/MODPACK_IMPORT_0.3.21_CN.md)
- [4.5.2 APK metadata audit](docs/AOC_4.5.2_METADATA_AUDIT_CN.md)
- [Runtime integration roadmap](docs/ROADMAP_RUNTIME_INTEGRATION_CN.md)
- [0.3.19 managed baseline status](docs/STATUS_0.3.19_CN.md)
- [0.3.19 import and device acceptance](docs/MODPACK_IMPORT_0.3.19_CN.md)
