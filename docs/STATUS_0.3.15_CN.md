# AOC Modern Warfare 0.3.15 — Android private native staging candidate

## 0.3.14 device screenshot: verified facts

The user's actual in-game diagnostic overlay showed:
- `Plugin component: ACTIVE`
- `Unity Update: OK`
- Frame and Update counters advanced together (2983 / 2983).
- Runtime state: `RUNTIME_INIT_FAILED`.
- Error: `DllNotFoundException: Unable to load shared library`.
- The displayed sidecar path was under `/storage/emulated/0/BepInEx_Android/.../BepInEx/plugins`.

This proves the BepInEx plugin, Unity component and Update callback were operational. It does not prove which exact Android linker condition caused the native load failure; direct loading from the shared-storage plugin directory was the observed path and the first condition addressed.

## 0.3.15 implementation

- Keep `libaoc_readonly_runtime.so` packaged next to the managed DLLs for launcher import.
- Resolve Android's app-private code-cache directory through Unity's AndroidJava bridge:
  - `UnityPlayer.currentActivity.getCodeCacheDir()`
  - fallback to `getCacheDir()`.
- Reject shared-storage paths (`/storage`, `/sdcard`, `/mnt/media_rw`).
- Copy the sidecar to `<app-private-code-cache>/AOCModernWarfare/native/`.
- Verify source and staged file SHA-256.
- Call `NativeLibrary.Load` on the private staged absolute path.
- Expand native loader exception diagnostics to identify missing/inaccessible/wrong-ABI/unresolved-dependency categories.
- Bump plugin and native identity to `AOCMW-0.3.15;abi=1`.

## 0.3.15 GitHub Actions verification

Run: [#46235760877](https://github.com/kilafuwumu410-hub/AOC-ModernWarfare-Android-1-/actions/runs/46235760877)

All four jobs completed successfully:
- Core build and contract.
- HostProbe candidate framework build and plugin compilation.
- Android NDK r27c ARM64 native build and ELF alignment/export validation.
- Candidate modpack package build.

Artifacts:
- HostProbe candidate: `aoc-modern-warfare-0.3.15-hostprobe-candidate`.
- Android native libraries: `aoc-modern-warfare-0.3.15-arm64-native-ci`.
- Candidate modpack: `aoc-modern-warfare-0.3.15-candidate-modpack`.

## Downloaded candidate package verification

The CI package artifact was downloaded and its nested modpack ZIP extracted for delivery.

- File: `AOC_ModernWarfare_0.3.15_Candidate_Modpack.zip`
- SHA-256: `bb4fd62d4b8765268cf730a84cb43309e2303e20d806737557af71a5f77e908e`
- ZIP CRC test: PASS.
- Manifest: valid JSON.
- `version=0.3.15-candidate`.
- `modCount=2`.
- Contains HostProbe DLL, Core DLL and `libaoc_readonly_runtime.so`.
- Sidecar: ELF64 / AArch64, Android API 28, built by NDK r27c.
- Every PT_LOAD segment is `0x4000` aligned.
- Dynamic dependencies: `libdl.so`, `libm.so`, `libc.so`.

## Next device validation

Import the 0.3.15 candidate ZIP, enable it and start the game. Expected result is either:

- `READONLY_RUNTIME_READY`: sidecar stage/load, ABI/build identity and main-thread mark all passed.
- A more specific `RUNTIME_INIT_FAILED` message showing whether JNI private-cache discovery, copying/hash validation or dynamic library linking failed.

Please send a screenshot of the new overlay. Do not clear BepInEx files or .NET cache.

## Compatibility and safety boundaries

- HostProbe still builds against the pinned public NextBep candidate framework, not the exact original Launcher v1.0.0-ci.2 assemblies. Device compatibility remains a separate test gate.
- CI success means compile/package success, not phone runtime success.
- The runtime remains read-only. No Nation/War/Map writes, gameplay method calls, AI orders or HUD writes are enabled.
- Reaching `READONLY_RUNTIME_READY` does not prove live Nation/War snapshot success.
- TroopManager visual counters are not actual per-country soldier headcount.
