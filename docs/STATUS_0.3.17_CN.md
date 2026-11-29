# AOC Modern Warfare 0.3.17 — Unity internal-cache native loader candidate

## Why 0.3.17 exists

The user's latest screenshot showed:
- HostProbe plugin component ACTIVE.
- Unity Update OK and continuously advancing.
- Runtime init failed with `MissingMethodException: UnityEngine.AndroidJavaObject.Call<AndroidJavaObject> not found`.

The 0.3.15/0.3.16 bootstrap attempted to obtain Android's internal cache by reflecting Unity's AndroidJavaObject generic `Call<T>` method. That reflection strategy has now been removed entirely.

## 0.3.17 implementation

- Resolve the staging directory through Unity's existing `Application.temporaryCachePath` property from UnityEngine.CoreModule.
- On Android Unity uses the application's temporary cache directory; unlike `persistentDataPath`, which Android documents as external app-specific storage, this cache path is intended for temporary application cache files.
- Require the returned path to start with `/data/`.
- Require the path to include the target game package `com.JoySparkGames.AgesofConflict`.
- Reject `/storage`, `/sdcard`, and `/mnt/media_rw`.
- Create the cache directory and perform a write/delete probe before any .so copy.
- Copy `libaoc_readonly_runtime.so` to `<temporaryCachePath>/AOCModernWarfare/native/`.
- Verify SHA-256 before and after staging.
- Load the staged absolute path only after path validation and checksum validation.
- Remove all Unity AndroidJavaObject.Call reflection code from the loader.
- Bump plugin and native build identity to `0.3.17` / `AOCMW-0.3.17;abi=1`.

## Important technical difference

The prior helper tried to discover generic methods dynamically; that is the exact stage reported failing by the user's screenshot. The new helper no longer uses Java reflection at all for cache discovery. It uses a Unity CoreModule property already available to the HostProbe project. If Unity returns a path that does not match the app's internal data directory, the plugin refuses to load a native library and shows the path validation error.

Unity's official API docs describe `Application.temporaryCachePath` as the temporary cache directory property in CoreModule. The Android internal path behavior is separately documented in Unity's platform API behavior; this implementation still confirms the actual device path at runtime before staging.

## CI and release status

0.3.17 source changes are committed. The new CI run must pass all of:
- Core .NET 10 Release build and behavior tests.
- Native C++17 syntax + source contracts.
- HostProbe candidate framework compile.
- Android NDK r27c ARM64 compile, ELF64/AArch64 and 16 KiB LOAD alignment.
- All 18 native exports.
- Candidate modpack CRC and manifest/package checks.

Do not use an older 0.3.16 artifact as a 0.3.17 test package.

## Device validation still required

The device's actual `Application.temporaryCachePath` value and Android dynamic-loader result can only be confirmed on the phone. The next expected state is `READONLY_RUNTIME_READY`. If it fails, the overlay should show either:
- a path validation/write error before loading;
- or a detailed dynamic-loader error after private-cache staging.

A successful runtime-ready marker does not itself prove GameData/Nation/War live snapshot success.

## Remaining scope boundaries

- The HostProbe candidate uses the pinned public NextBep framework build; it has not been proven identical to the user's original Launcher `v1.0.0-ci.2` assemblies.
- Runtime remains read-only. No game state writes, gameplay method calls, AI orders, or HUD writes are enabled.
- TroopManager visual object counts are not actual country soldier manpower.
- Frontline simulation/encirclement losses/AI remain Core models, not in-game integrated behavior.
