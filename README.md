# AOC Modern Warfare (Android)

Android MOD source project for Ages of Conflict: World War Simulator.

## Target environment
- Package: `com.JoySparkGames.AgesofConflict`
- Game: 4.5.2 / version code 111
- Unity: 6000.3.8f1
- Runtime: IL2CPP, Android ARM64-v8a
- User-reported loader: BepInEx Android Launcher v1.0.0-ci.2 (exact ABI compatibility remains unverified)

## Confirmed stable fallback — 0.3.19

The user confirmed 0.3.19 can enter the game and continue playing. Keep the 0.3.19 managed-only modpack as the recovery baseline.

## Current candidate — 0.3.22 STAGED NATIVE DIAGNOSTIC

0.3.21's one-shot manual activation caused the game to exit after the button was pressed. The user disabled 0.3.21 and confirmed 0.3.19 still enters normally. 0.3.22 replaces the one-shot activation with six explicit gates:

0. Prepare a private cache copy of the sidecar and set the resolver. No native library is loaded.
1. Load the ARM64 sidecar file only. No exported function is called.
2. Read the sidecar ABI and build identity only.
3. Open `libil2cpp.so` and resolve the required export addresses with `dlsym`. This stage does not invoke any IL2CPP API function.
4. Initialize the read-only bridge by adopting the preflighted function table. No scene lookup or game object access.
5. Check/register the current Unity callback thread as an IL2CPP VM thread.

Every press executes only one gate. A managed failure locks later gates for the process. The sidecar and preflighted library handles are retained; they are not unloaded from an active game process.

**0.3.22 does not search for GameData/Nation/War objects, read gameplay data, scan the map, change game state, or modify saves.** The purpose is to isolate the crash boundary before any game object access is reintroduced.

The candidate is not phone-tested. Native faults such as SIGSEGV may still terminate the process, so each gate must be tested separately and the user should stop after a failed stage.

## Runtime evidence and gameplay work still outstanding

The 4.5.2 metadata audit identifies Nation, War, GameData, LandTile, TroopManager and WarBorder classes.

- 0.3.20 contains read-only map graph and conservative pocket-candidate analysis.
- Per-war participant lists and raw `combatEfficiency` scores can be aggregated. CE is a rating/score, **not verified soldier headcount**.
- `TroopManager.unitsCount` and `marchersCount` are global visual-object counters, not national manpower.
- `WarBorder.unitsByTile` runtime type and element semantics still need live validation.
- No verified per-country soldier headcount source has been found.
- No in-game dynamic manpower HUD, attrition, troop elimination, supply cut-off, frontline movement or AI modification is active.

Do not mark gameplay integration complete until device tests identify real live manpower data and demonstrate correct save/reload behavior.

## Documentation
- [0.3.22 staged diagnostic status](docs/STATUS_0.3.22_CN.md)
- [0.3.22 staged diagnostic import guide](docs/MODPACK_IMPORT_0.3.22_CN.md)
- [0.3.21 one-shot crash record](docs/STATUS_0.3.21_CN.md)
- [4.5.2 APK metadata audit](docs/AOC_4.5.2_METADATA_AUDIT_CN.md)
- [Runtime integration roadmap](docs/ROADMAP_RUNTIME_INTEGRATION_CN.md)
- [0.3.19 managed baseline status](docs/STATUS_0.3.19_CN.md)
