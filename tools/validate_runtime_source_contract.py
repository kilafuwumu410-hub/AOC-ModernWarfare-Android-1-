from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
checks = {
    "managed native ABI bridge exists": (ROOT / "src/AOC.ModernWarfare.Core/Il2CppNativeBridge.cs").is_file(),
    "IL2CPP metadata inventory exists": (ROOT / "src/AOC.ModernWarfare.Core/Il2CppRuntimeInspector.cs").is_file(),
    "schema validator exists": (ROOT / "src/AOC.ModernWarfare.Core/RuntimeSchemaValidator.cs").is_file(),
    "game snapshot reader exists": (ROOT / "src/AOC.ModernWarfare.Core/AocGameDataSnapshotReader.cs").is_file(),
    "troop snapshot reader exists": (ROOT / "src/AOC.ModernWarfare.Core/AocTroopManagerSnapshotReader.cs").is_file(),
    "Unity host probe exists": (ROOT / "src/AOC.ModernWarfare.HostProbe/HostProbeBehaviour.cs").is_file(),
    "read-only native runtime exists": (ROOT / "native/aoc_readonly_runtime.cpp").is_file(),
    "native runtime declares no write API": "write_field" not in (ROOT / "native/aoc_readonly_runtime.h").read_text(encoding="utf-8").lower(),
}
cs = ROOT / "src/AOC.ModernWarfare.Core"
for expected in (
    "Il2CppRuntimeInspector.cs", "RuntimeSchemaValidator.cs", "Il2CppReadOnlyGameAdapter.cs",
    "AocGameDataSnapshotReader.cs", "AocTroopManagerSnapshotReader.cs",
    "AocLiveSnapshotCoordinator.cs", "UnityMainThreadDispatcher.cs"
):
    checks[f"Core source present: {expected}"] = (cs / expected).is_file()

native = (ROOT / "native/aoc_readonly_runtime.cpp").read_text(encoding="utf-8")
for symbol in (
    "aoc_rt_abi_version_v1", "aoc_rt_build_id_v1", "aoc_rt_initialize_v1",
    "aoc_rt_mark_unity_main_thread_v1", "aoc_rt_find_unique_scene_object_v1",
    "aoc_rt_read_object_list_field_v1", "aoc_rt_read_int32_list_field_v1",
    "il2cpp_gchandle_new", "il2cpp_gchandle_get_target"
):
    checks[f"Native runtime contract: {symbol}"] = symbol in native

host = (ROOT / "src/AOC.ModernWarfare.HostProbe/HostProbeBehaviour.cs").read_text(encoding="utf-8")
host_project = (ROOT / "src/AOC.ModernWarfare.HostProbe/AOC.ModernWarfare.HostProbe.csproj").read_text(encoding="utf-8")
plugin = (ROOT / "src/AOC.ModernWarfare.HostProbe/HostProbePlugin.cs").read_text(encoding="utf-8")
checks["in-game diagnostics overlay is compiled"] = "private void OnGUI()" in host
checks["Unity IMGUI is resolved by reflection without compile-time reference"] = "UnityEngine.IMGUIModule" in host and "ResolveGuiMethods" in host and "UnityEngine.IMGUIModule.dll" not in host_project
checks["HostProbe reports 0.3.18"] = 'PluginVersion = "0.3.18.0"' in plugin
bootstrap = (ROOT / "src/AOC.ModernWarfare.HostProbe/AocNativeLibraryBootstrap.cs").read_text(encoding="utf-8")
checks["native sidecar stages to Unity internal temporary cache"] = "Application.temporaryCachePath" in bootstrap and "StagePrivateCopy" in bootstrap
bootstrap = (ROOT / "src/AOC.ModernWarfare.HostProbe/AocNativeLibraryBootstrap.cs").read_text(encoding="utf-8")
checks["native sidecar is staged into Android internal cache"] = "Application.temporaryCachePath" in bootstrap and "StagePrivateCopy" in bootstrap and "NativeLibrary.Load(_stagedRuntimePath)" not in bootstrap
checks["native sidecar refuses shared-storage loading"] = "IsSharedStoragePath" in bootstrap and "Refusing to stage native code in shared storage" in bootstrap
checks["native cache path is restricted to target app internal storage"] = 'StartsWith("/data/"' in bootstrap and "com.JoySparkGames.AgesofConflict" in bootstrap
checks["AndroidJavaObject reflection path is removed"] = "InvokeGeneric" not in bootstrap and "AndroidJavaObject.Call<T>" not in bootstrap
checks["cache write probe is performed before staging"] = ".aocmw_cache_write_test" in bootstrap and "File.WriteAllText(probe" in bootstrap
checks["native and managed build identity is 0.3.17"] = "AOCMW-0.3.17;abi=1" in (ROOT / "native/aoc_readonly_runtime.cpp").read_text(encoding="utf-8") and "AOCMW-0.3.17;abi=1" in (ROOT / "src/AOC.ModernWarfare.Core/Il2CppNativeBridge.cs").read_text(encoding="utf-8")
for marker in ("UNITY_UPDATE_FIRST", "READONLY_RUNTIME_READY", "CaptureLiveSnapshot", "AOC-MW-LIVE-SNAPSHOT"):
    checks[f"HostProbe marker/flow: {marker}"] = marker in host

checks["diagnostic overlay version is 0.3.18 SAFE MODE"] = 'AOC Modern Warfare 0.3.18 — SAFE MODE' in host
checks["safe mode disables native bootstrap call site"] = "SAFE_MODE_NATIVE_DISABLED" in host and "TryInitializeLiveRuntime(frame)" not in host and "CaptureLiveSnapshot();" not in host
checks["safe mode does not invoke native resolver"] = "AocNativeLibraryBootstrap.Configure(directory)" in host and "TryInitializeLiveRuntime(frame)" not in host

failed = [name for name, ok in checks.items() if not ok]
for name, ok in checks.items():
    print(("PASS" if ok else "FAIL") + ": " + name)
print(f"\nRESULT: {len(checks)-len(failed)}/{len(checks)} source-contract checks passed")
if failed:
    print("Failed checks: " + ", ".join(failed), file=sys.stderr)
    raise SystemExit(1)
