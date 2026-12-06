# AOC Modern Warfare (Android)

Android MOD source project for Ages of Conflict: World War Simulator.

## Target environment
- Package: `com.JoySparkGames.AgesofConflict`
- Game: 4.5.2 / version code 111
- Unity: 6000.3.8f1
- Runtime: IL2CPP, Android ARM64-v8a
- User-reported loader: BepInEx Android Launcher v1.0.0-ci.2 (exact ABI compatibility remains unverified)

## Stable fallback — 0.3.19
The user confirmed 0.3.19 can enter the game and continue playing. Keep the 0.3.19 managed-only modpack as the recovery baseline.

## Current candidate — 0.3.24 ANDROID PRIVATE CACHE
On the target phone, 0.3.23 passed Stage 0 and failed Stage 1 with:
`UnityEngine.Application::get_temporaryCachePath_Injected was not resolved`.
The failure occurred while resolving Unity's temporary cache property, before directory creation, file copying or native loading.

0.3.24 removes that Unity property call entirely. Stage 1 instead searches only the known private cache locations for the target package:
- `/data/user/0/com.JoySparkGames.AgesofConflict/cache`
- `/data/data/com.JoySparkGames.AgesofConflict/cache`
- `/data/user_de/0/com.JoySparkGames.AgesofConflict/cache`

It only reads directory metadata; it does not create files or invoke Unity/Java/JNI APIs. If no existing path is accessible, it reports the checked paths and locks later stages.

The diagnostic sequence remains nine independent manual gates:
0. Check plugin directory, sidecar existence and size only.
1. Resolve existing Android package-private cache directory without Unity API or writes.
2. Copy sidecar and verify SHA-256 only.
3. Register DllImport resolver only.
4. Load sidecar only.
5. Check ABI and build identity.
6. Open libil2cpp and resolve symbols without invoking IL2CPP APIs.
7. Initialize read-only bridge without scene search.
8. Check/register current Unity / IL2CPP VM thread.

Every press executes one stage. A caught managed error locks later stages. Native faults may still crash the process. This build is a diagnostic candidate and has not yet been tested on the target phone.

0.3.24 does not find GameData/Nation/War objects, read gameplay state, scan the map, or change game state.

## Gameplay work still outstanding
- No verified per-country soldier headcount source has been found.
- combatEfficiency is a score, not soldier headcount.
- WarBorder.unitsByTile runtime contents have not been validated.
- No in-game dynamic manpower HUD, attrition, troop elimination, supply cut-off, frontline movement or AI modification is active.

## Documentation
- [0.3.24 Android private-cache status](docs/STATUS_0.3.24_CN.md)
- [0.3.24 import and test guide](docs/MODPACK_IMPORT_0.3.24_CN.md)
- [0.3.23 cache-stage isolation status](docs/STATUS_0.3.23_CN.md)
- [0.3.22 staged diagnostic status](docs/STATUS_0.3.22_CN.md)
- [0.3.21 crash record](docs/STATUS_0.3.21_CN.md)
- [4.5.2 APK metadata audit](docs/AOC_4.5.2_METADATA_AUDIT_CN.md)
- [Runtime integration roadmap](docs/ROADMAP_RUNTIME_INTEGRATION_CN.md)
