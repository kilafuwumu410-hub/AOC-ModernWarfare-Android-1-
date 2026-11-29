from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]

def read(relative: str) -> str:
    path = ROOT / relative
    if not path.is_file():
        raise FileNotFoundError(path)
    return path.read_text(encoding="utf-8")

checks = {
    "managed native ABI bridge exists": (ROOT / "src/AOC.ModernWarfare.Core/Il2CppNativeBridge.cs").is_file(),
    "IL2CPP metadata inventory exists": (ROOT / "src/AOC.ModernWarfare.Core/Il2CppRuntimeInspector.cs").is_file(),
    "schema validator exists": (ROOT / "src/AOC.ModernWarfare.Core/RuntimeSchemaValidator.cs").is_file(),
    "game snapshot reader exists": (ROOT / "src/AOC.ModernWarfare.Core/AocGameDataSnapshotReader.cs").is_file(),
    "troop snapshot reader exists": (ROOT / "src/AOC.ModernWarfare.Core/AocTroopManagerSnapshotReader.cs").is_file(),
    "Unity host probe exists": (ROOT / "src/AOC.ModernWarfare.HostProbe/HostProbeBehaviour.cs").is_file(),
    "read-only native runtime exists": (ROOT / "native/aoc_readonly_runtime.cpp").is_file(),
    "native runtime declares no write API": "write_field" not in read("native/aoc_readonly_runtime.h").lower(),
}

cs = ROOT / "src/AOC.ModernWarfare.Core"
for expected in (
    "Il2CppRuntimeInspector.cs", "RuntimeSchemaValidator.cs", "Il2CppReadOnlyGameAdapter.cs",
    "AocGameDataSnapshotReader.cs", "AocTroopManagerSnapshotReader.cs",
    "AocLiveSnapshotCoordinator.cs", "UnityMainThreadDispatcher.cs"
):
    checks[f"Core source present: {expected}"] = (cs / expected).is_file()

native = read("native/aoc_readonly_runtime.cpp")
for symbol in (
    "aoc_rt_abi_version_v1", "aoc_rt_build_id_v1", "aoc_rt_initialize_v1",
    "aoc_rt_mark_unity_main_thread_v1", "aoc_rt_find_unique_scene_object_v1",
    "aoc_rt_read_object_list_field_v1", "aoc_rt_read_int32_list_field_v1",
    "il2cpp_gchandle_new", "il2cpp_gchandle_get_target"
):
    checks[f"Native source contract: {symbol}"] = symbol in native

host = read("src/AOC.ModernWarfare.HostProbe/HostProbeBehaviour.cs")
plugin = read("src/AOC.ModernWarfare.HostProbe/HostProbePlugin.cs")
project = read("src/AOC.ModernWarfare.HostProbe/AOC.ModernWarfare.HostProbe.csproj")
checks["HostProbe reports 0.3.18"] = 'PluginVersion = "0.3.18.0"' in plugin
checks["diagnostic overlay is present"] = "private void OnGUI()" in host
checks["diagnostic overlay label is 0.3.18 SAFE MODE"] = "AOC Modern Warfare 0.3.18 — SAFE MODE" in host
checks["IMGUI is reflection-resolved without compile-time module reference"] = (
    "UnityEngine.IMGUIModule" in host and "ResolveGuiMethods" in host
    and "UnityEngine.IMGUIModule.dll" not in project
)
checks["safe-mode marker is emitted"] = "[AOC-MW-SAFE-MODE] SAFE_MODE_NATIVE_DISABLED" in host

update_start = host.find("private void Update()")
update_end = host.find("private void TryInitializeLiveRuntime", update_start + 1)
update_body = host[update_start:update_end] if update_start >= 0 and update_end > update_start else ""
checks["Unity Update method found"] = bool(update_body)
checks["safe-mode Update does not call live native initializer"] = "TryInitializeLiveRuntime(" not in update_body
checks["safe-mode Update does not capture live snapshots"] = "CaptureLiveSnapshot(" not in update_body
checks["safe-mode Update does not configure native resolver"] = "AocNativeLibraryBootstrap.Configure(" not in update_body
checks["safe-mode overlay status is assigned"] = '_overlayRuntimeStatus = "SAFE_MODE_NATIVE_DISABLED"' in update_body

packager = read("tools/package_candidate_modpack.py")
checks["safe package uses 0.3.18 manifest version"] = '"version": "0.3.18-safe-mode"' in packager
checks["safe package includes managed HostProbe and Core only"] = (
    "AOC.ModernWarfare.HostProbe.dll" in packager
    and "AOC.ModernWarfare.Core.dll" in packager
    and "libaoc_readonly_runtime.so" not in packager
)
checks["safe packager rejects native shared-library payloads"] = 'endswith((".so", ".dylib"' in packager

workflow = read(".github/workflows/core-static-check.yml")
checks["CI artifact names are 0.3.18"] = "aoc-modern-warfare-0.3.18-hostprobe-candidate" in workflow and "aoc-modern-warfare-0.3.18-safe-mode-modpack" in workflow
checks["CI no longer builds a native payload in safe mode"] = "android-arm64-native" not in workflow
checks["CI package job depends only on HostProbe"] = "needs: [hostprobe-candidate-build]" in workflow
checks["CI package output is the safe-mode ZIP"] = "AOC_ModernWarfare_0.3.18_SafeMode_Modpack.zip" in workflow

failed = [name for name, ok in checks.items() if not ok]
for name, ok in checks.items():
    print(("PASS" if ok else "FAIL") + ": " + name)
print(f"\nRESULT: {len(checks)-len(failed)}/{len(checks)} source-contract checks passed")
if failed:
    print("Failed checks: " + ", ".join(failed), file=sys.stderr)
    raise SystemExit(1)
