from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]

def read(relative: str) -> str:
    path = ROOT / relative
    if not path.is_file():
        raise FileNotFoundError(path)
    return path.read_text(encoding="utf-8")

checks = {
    "game-data reader exists": (ROOT / "src/AOC.ModernWarfare.Core/AocGameDataSnapshotReader.cs").is_file(),
    "troop-manager reader exists": (ROOT / "src/AOC.ModernWarfare.Core/AocTroopManagerSnapshotReader.cs").is_file(),
    "territory graph reader exists": (ROOT / "src/AOC.ModernWarfare.Core/AocTerritoryGraphSnapshotReader.cs").is_file(),
    "encirclement simulation exists": (ROOT / "src/AOC.ModernWarfare.Core/EncirclementDetector.cs").is_file(),
    "front manpower aggregator exists": (ROOT / "src/AOC.ModernWarfare.Core/FrontManpowerAggregator.cs").is_file(),
    "frontline simulation exists": (ROOT / "src/AOC.ModernWarfare.Core/FrontlineOperationsEngine.cs").is_file(),
    "managed HostProbe source exists": (ROOT / "src/AOC.ModernWarfare.HostProbe/HostProbeBehaviour.cs").is_file(),
    "staged diagnostic runner exists": (ROOT / "src/AOC.ModernWarfare.HostProbe/AocStagedNativeDiagnostic.cs").is_file(),
    "native runtime source exists": (ROOT / "native/aoc_readonly_runtime.cpp").is_file(),
    "native header has no write API": "write_field" not in read("native/aoc_readonly_runtime.h").lower(),
}

host = read("src/AOC.ModernWarfare.HostProbe/HostProbeBehaviour.cs")
plugin = read("src/AOC.ModernWarfare.HostProbe/HostProbePlugin.cs")
staged = read("src/AOC.ModernWarfare.HostProbe/AocStagedNativeDiagnostic.cs")
bootstrap = read("src/AOC.ModernWarfare.HostProbe/AocNativeLibraryBootstrap.cs")
bridge = read("src/AOC.ModernWarfare.Core/Il2CppNativeBridge.cs")
project = read("src/AOC.ModernWarfare.HostProbe/AOC.ModernWarfare.HostProbe.csproj")
cpp = read("native/aoc_readonly_runtime.cpp")
header = read("native/aoc_readonly_runtime.h")
workflow = read(".github/workflows/core-static-check.yml")
packer = read("tools/package_candidate_modpack_0_3_23.py")

checks["HostProbe version is 0.3.24"] = 'PluginVersion = "0.3.24.0"' in plugin
checks["0.3.24 cache-stage overlay is present"] = "ANDROID PRIVATE CACHE" in host and "private void OnGUI()" in host
checks["Unity GUI remains reflection-resolved"] = "UnityEngine.IMGUIModule" in host and "ResolveGuiMethods" in host
checks["one stage is invoked per button press"] = "RunNextStage();" in host and "RUN STAGE 0" in host
checks["managed Load/Awake/Update never loads native sidecar"] = (
    "NativeLibrary" not in plugin + host[:host.find("private void OnGUI()")]
    and "RunNextStage" not in host[:host.find("private void OnGUI()")]
)
checks["HostProbe has no direct game-object lookup"] = "FindUniqueSceneObject" not in host and "CaptureFromScene" not in host
checks["HostProbe has no background-thread startup path"] = "System.Threading" not in host and "new Thread" not in host and "ThreadPool" not in host
checks["HostProbe has no P/Invoke imports"] = "DllImport" not in host
checks["HostProbe project references Core assembly"] = 'ProjectReference Include="../AOC.ModernWarfare.Core/AOC.ModernWarfare.Core.csproj"' in project
checks["plugin load marker explicitly reports no native load"] = "native_load=NOT_ATTEMPTED" in host
checks["stage runner has exactly nine named gates"] = all(x in staged for x in ["CHECK PLUGIN FOLDER ONLY", "RESOLVE ANDROID PRIVATE CACHE", "COPY SIDECAR TO PRIVATE CACHE", "REGISTER DLL RESOLVER", "LOAD SIDECAR ONLY", "CHECK ABI AND BUILD ID", "PREFLIGHT libil2cpp SYMBOLS", "INITIALIZE READ-ONLY BRIDGE", "CHECK UNITY / IL2CPP THREAD"])
checks["stage 0 only checks plugin directory and sidecar metadata"] = "ValidatePackagedSidecar(_pluginDirectory)" in staged and "ValidatePackagedSidecar" in bootstrap
checks["stage 1 resolves Android private cache without Unity API"] = "ResolveAndroidPrivateCacheDirectory()" in staged and "ResolveAndroidPrivateCacheDirectory" in bootstrap and "Application.temporaryCachePath" not in bootstrap and "using UnityEngine;" not in bootstrap

stage0_body = staged[staged.find("private void ValidatePluginFolderOnly"):staged.find("private void ReadAndroidPrivateCachePathOnly")]
checks["stage 0 contains no Unity, NativeLibrary, resolver or native calls"] = bool(stage0_body) and all(x not in stage0_body for x in ["Application.", "NativeLibrary.", "RegisterResolver(", "SetDllImportResolver", "DllImport("])
checks["Android cache lookup does not create or write files"] = "Directory.CreateDirectory" not in bootstrap[bootstrap.find("public static string ResolveAndroidPrivateCacheDirectory"):bootstrap.find("public static string CopySidecarToPrivateCache")] and "File.Copy(" not in bootstrap[bootstrap.find("public static string ResolveAndroidPrivateCacheDirectory"):bootstrap.find("public static string CopySidecarToPrivateCache")]
checks["sidecar file copy is isolated from resolver registration"] = "SetDllImportResolver" not in bootstrap[bootstrap.find("public static string CopySidecarToPrivateCache"):bootstrap.find("public static void RegisterResolver")]
checks["resolver registration does not load a native library"] = "NativeLibrary.Load" not in bootstrap[bootstrap.find("public static void RegisterResolver"):bootstrap.find("public static IntPtr AcquireIl2CppHandle")]
checks["stage runner maps all nine operations in order"] = all(x in staged for x in ["case 0: ValidatePluginFolderOnly()", "case 1: ReadAndroidPrivateCachePathOnly()", "case 2: CopySidecarOnly()", "case 3: RegisterResolverOnly()", "case 4: LoadSidecarOnly()", "case 5: CheckAbiAndBuildId()", "case 6: PreflightIl2CppSymbols()", "case 7: InitializeReadOnlyBridge()", "case 8: CheckUnityIl2CppThread()"])
checks["stage 6 runs libil2cpp symbol preflight"] = "case 6: PreflightIl2CppSymbols()" in staged and "aoc_rt_preflight_il2cpp_v1" in staged
checks["stage 7 initializes bridge without scene search"] = "case 7: InitializeReadOnlyBridge()" in staged and "_runtime.Initialize(IntPtr.Zero)" in staged
checks["stage 8 checks VM main thread"] = "case 8: CheckUnityIl2CppThread()" in staged and "_runtime.MarkCurrentThreadAsUnityMainThread()" in staged

checks["stage 2 only copies and verifies sidecar file"] = "CopySidecarToPrivateCache" in staged and "ComputeSha256" in bootstrap
checks["stage 3 only registers resolver without loading native code"] = "RegisterResolver(_pluginDirectory, _stagedSidecarPath)" in staged and "SetDllImportResolver" in bootstrap
checks["stage 4 is the only explicit sidecar load stage"] = "case 4: LoadSidecarOnly()" in staged and "NativeLibrary.Load(_stagedSidecarPath)" in staged
checks["stage 5 checks ABI/build ID only"] = "case 5: CheckAbiAndBuildId()" in staged and "AOCMW-0.3.24;abi=1;" in staged
checks["stage runner locks after first managed failure"] = "_faulted = true" in staged and "if (_faulted || Complete) return;" in staged
checks["stage runner never automatically advances multiple steps"] = "RunNextStage()" in staged and "for (" not in staged and "while (" not in staged
checks["staged runner does not read Nation, War or map fields"] = all(x not in staged for x in ["ReadInt32(", "ReadString(", "ReadObject(", "CaptureFromScene", "Nation.tiles", "WarBorder"])
checks["native sidecar handle is intentionally retained"] = "_sidecarHandle = NativeLibrary.Load(_stagedSidecarPath)" in staged and "NativeLibrary.Free" not in staged
checks["native bootstrap exposes private staged copy path"] = "StagedRuntimePath => _stagedRuntimePath" in bootstrap and "ResolveAndroidPrivateCacheDirectory" in bootstrap and "Application.temporaryCachePath" not in bootstrap

checks["native ABI declares a separate preflight function"] = "aoc_rt_preflight_il2cpp_v1" in header
checks["native sidecar identity is 0.3.24"] = "AOCMW-0.3.24;abi=1;" in cpp
checks["managed bridge requires 0.3.24 build identity"] = "AOCMW-0.3.24;abi=1;" in bridge
preflight_start = cpp.find("AOC_EXPORT int aoc_rt_preflight_il2cpp_v1()")
preflight_end = cpp.find("AOC_EXPORT int aoc_rt_initialize_v1", preflight_start)
preflight_body = cpp[preflight_start:preflight_end] if preflight_start >= 0 and preflight_end > preflight_start else ""
checks["native preflight only opens library and resolves symbol addresses"] = (
    "dlopen(" in preflight_body and "resolve_all(lib,api)" in preflight_body
    and "g_api." not in preflight_body and "ThreadScope" not in preflight_body
)
init_start = cpp.find("AOC_EXPORT int aoc_rt_initialize_v1")
init_end = cpp.find("AOC_EXPORT int aoc_rt_mark_unity_main_thread_v1", init_start)
init_body = cpp[init_start:init_end] if init_start >= 0 and init_end > init_start else ""
checks["native initialize reuses preflight function table"] = "g_preflight_ok" in init_body and "g_preflight_api" in init_body
checks["native preflight retains dlopen handle for next stage"] = "g_preflight_library=lib" in preflight_body and "g_preflight_owns_library=true" in preflight_body

# Keep the 0.3.20 read-only map/frontline foundation intact; no 0.3.22 gameplay writes.
game_reader = read("src/AOC.ModernWarfare.Core/AocGameDataSnapshotReader.cs")
troop_reader = read("src/AOC.ModernWarfare.Core/AocTroopManagerSnapshotReader.cs")
graph_reader = read("src/AOC.ModernWarfare.Core/AocTerritoryGraphSnapshotReader.cs")
detector = read("src/AOC.ModernWarfare.Core/EncirclementDetector.cs")
schema = read("src/AOC.ModernWarfare.Core/RuntimeSchemaValidator.cs")
inspector = read("src/AOC.ModernWarfare.Core/Il2CppRuntimeInspector.cs")
frontline = read("src/AOC.ModernWarfare.Core/FrontlineOperationsEngine.cs")
tests = read("tests/AOC.ModernWarfare.Core.Tests/Program.cs")
coordinator = read("src/AOC.ModernWarfare.Core/AocLiveSnapshotCoordinator.cs")
checks["graph reader validates List<LandTile> at runtime"] = "expected List<LandTile>" in graph_reader and "AocTerritoryGraphSnapshot.RuntimeTypeName" in graph_reader
checks["graph reader captures four tile-neighbor fields"] = all(x in graph_reader for x in ['"pright"', '"pleft"', '"pup"', '"pdown"'])
checks["graph reader reads current tile owner"] = 'ReadObject(tile, "_owner", "NationBase")' in graph_reader
checks["graph reader treats missing edges as unknown"] = "NullNeighborEdgeCount" in graph_reader and "HasUnknownBoundaryEdges = true" in graph_reader
checks["GameData reader can gate the expensive graph scan"] = "if (includeTerritoryGraph)" in game_reader
checks["runtime inventory includes LandTile"] = '"LandTile"' in inspector
checks["schema validates LandTile and NationBase"] = '"LandTile"' in schema and '"NationBase"' in schema
checks["WarBorder reader captures both participant IDs"] = 'ReadObject(borders[i], "nation", "NationBase")' in troop_reader and 'ReadObject(borders[i], "enemy", "NationBase")' in troop_reader
checks["WarBorder runtime field type is inspected without assumed contents"] = 'GetFieldType(borders[i], "unitsByTile")' in troop_reader
checks["pocket detector requires confirmed hostile territory edges"] = "DetectFullySealedComponents" in detector and "hostiles.Contains(neighbor.OwnerNationId)" in detector and "IsHeuristic = true" in detector
checks["unknown boundaries prevent sealed classification"] = "node.HasUnknownBoundaryEdges" in detector
checks["country tile counts are not labelled manpower"] = "OwnedTileCount" in game_reader and "OccupiedTileCount" in game_reader and "not a verified soldier headcount" in game_reader
checks["frontline CE score stays separate from simulated manpower"] = "FriendlyCombatEfficiencyScore" in frontline and "EnemyCombatEfficiencyScore" in frontline
checks["war participants aggregate raw CE scores by side"] = "FriendlyCombatEfficiencyScore +=" in game_reader and "EnemyCombatEfficiencyScore +=" in game_reader
checks["schema validates game CE and troop visual method names"] = "GetDisplayCE" in schema and "DisplayCEtoInternal" in schema and "CEToStep" in schema and "UpdateWarBorder" in schema
checks["read-only game reader does not call game write methods"] = ".ModifyCE(" not in game_reader and ".IncreaseCE(" not in game_reader and ".DecreaseCE(" not in game_reader
checks["multi-country CE aggregation has a behavior test"] = "multi-country raw combat-efficiency score is aggregated by war side" in tests
checks["diagnostic coordinator keeps raw CE score label"] = "war_ce_raw_scores" in coordinator

checks["0.3.22 packager includes HostProbe, Core and native library"] = all(x in packer for x in ["AOC.ModernWarfare.HostProbe.dll", "AOC.ModernWarfare.Core.dll", "libaoc_readonly_runtime.so"])
checks["0.3.24 packager sets cache-stage-isolation version"] = "0.3.24-cache-stage-isolation" in packer
checks["CI builds pinned Android ARM64 sidecar"] = "android-native-build:" in workflow and "ANDROID_ABI=arm64-v8a" in workflow and "aoc_readonly_runtime" in workflow
checks["CI packages 0.3.24 HostProbe and Core artifacts"] = "aoc-modern-warfare-0.3.24-hostprobe-candidate" in workflow and "AOC.ModernWarfare.Core.dll" in workflow
checks["CI creates 0.3.24 cache-stage-isolation package"] = "AOC_ModernWarfare_0.3.24_CacheStageIsolation_Modpack.zip" in workflow
checks["CI waits for managed and native candidate builds"] = "needs: [hostprobe-candidate-build, android-native-build]" in workflow

failed = [name for name, ok in checks.items() if not ok]
for name, ok in checks.items():
    print(("PASS" if ok else "FAIL") + ": " + name)
print(f"\nRESULT: {len(checks)-len(failed)}/{len(checks)} source-contract checks passed")
if failed:
    print("Failed checks: " + ", ".join(failed), file=sys.stderr)
    raise SystemExit(1)
