# AOC Modern Warfare 0.3.15 — Android private native staging candidate

## 0.3.14 device evidence

The user's screenshot showed:
- `Plugin component: ACTIVE`
- `Unity Update: OK`
- Frame and Update counters: 2983 / 2983
- `RUNTIME_INIT_FAILED`
- `DllNotFoundException: Unable to load shared library`
- The reported path is under `/storage/emulated/0/BepInEx_Android/.../BepInEx/plugins`.

This confirms BepInEx plugin loading, Unity component attachment and Unity Update. The failure is at native sidecar loading. The screenshot alone does not identify whether the exact cause is shared-storage execution restrictions, linker namespace/dependency resolution, wrong ABI, or another loader error. In 0.3.14 the bootstrap attempted to load the .so directly from the plugin directory.

## 0.3.15 implementation

- Keep `libaoc_readonly_runtime.so` in the modpack so the Launcher imports it with the plugin.
- Resolve the Android app-private code-cache directory through Unity's AndroidJava bridge:
  - `UnityPlayer.currentActivity.getCodeCacheDir()`
  - fallback to `getCacheDir()`.
- Reject shared-storage paths (`/storage`, `/sdcard`, `/mnt/media_rw`).
- Copy the sidecar to `<app-private-code-cache>/AOCModernWarfare/native/`.
- Verify SHA-256 after copying.
- Call `NativeLibrary.Load` only on the private staged absolute path.
- Expand native load errors to mention missing file, inaccessible path, wrong ABI or unresolved `DT_NEEDED` dependency.
- Bump plugin and native identity to `AOCMW-0.3.15;abi=1`.

## Device validation still required

The new path is not yet verified on the user's phone. A successful CI build will only prove the code compiles and packages. The next target is `READONLY_RUNTIME_READY`; if the new version still fails, the expanded error should distinguish staging/JNI issues from the dynamic linker's load error.

## Compatibility and safety boundaries

- Candidate framework still uses a pinned public NextBep build, not the exact original Launcher v1.0.0-ci.2 assemblies.
- Runtime remains read-only. No Nation/War/Map writes, gameplay method calls, AI orders or HUD writes are enabled.
- `READONLY_RUNTIME_READY` is not the same as a successful live GameData/Nation/War snapshot.
- Actual country manpower, encirclement attrition integration and AI control remain unverified.
