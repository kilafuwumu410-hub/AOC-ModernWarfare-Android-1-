# AOC Modern Warfare (Android)

An Android mod project for **Ages of Conflict: World War Simulator**.

## Target environment

- Game package: `com.JoySparkGames.AgesofConflict`
- Game version inspected: `4.5.2` (version code `111`)
- Unity: `6000.3.8f1`
- Runtime: IL2CPP, Android ARM64-v8a
- Loader target: BepInEx Android Launcher `v1.0.0-ci.2` (the exact runtime assemblies still need to be verified against the installed launcher)

## Planned gameplay systems

1. **Dynamic frontline manpower** — aggregate the forces of every country participating on a front and display the total near that front; refresh as the underlying war state changes.
2. **Encirclement and destruction** — apply rapidly increasing losses to forces cut off by an encirclement, then remove them only when the game state confirms their destruction.
3. **Modern frontline movement** — reduce implausibly rapid map-wide advances and model more gradual, contested front changes.
4. **Improved country AI** — improve operational decisions while keeping game-owned state changes behind validated runtime adapters.

## Runtime safety rules

- Do not assume IL2CPP field offsets, object addresses, or method signatures from metadata names alone.
- Discover and validate runtime objects before reading them.
- Keep game interaction on the Unity main thread.
- Treat read-only discovery as the first integration milestone; do not write to game state until the relevant types and APIs are validated.
- Never report a feature as device-tested without a real device log from the target game and launcher.

## Project status

The GitHub integration branch is being initialized. The repository bootstrap and status record are not the complete mod source, an installable modpack, or a compiled Android artifact. See [the 0.3.12 status record](docs/STATUS_0.3.12_CN.md) for the verified progress and remaining build blockers.

## Development

The next milestone is to import the complete 0.3.12 source tree, verify the exact BepInEx/Il2CppInterop reference set, then build and validate the host probe before connecting live Nation/War data.
