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
    "encirclement simulation exists": (ROOT / "src/AOC.ModernWarfare.Core/EncirclementDetector.cs").is_file(),
    "front manpower aggregator exists": (ROOT / "src/AOC.ModernWarfare.Core/FrontManpowerAggregator.cs").is_file(),
    "frontline simulation exists": (ROOT / "src/AOC.ModernWarfare.Core/FrontlineOperationsEngine.cs").is_file(),
    "managed HostProbe source exists": (ROOT / "src/AOC.ModernWarfare.HostProbe/HostProbeBehaviour.cs").is_file(),
    "manual diagnostic session exists": (ROOT / "src/AOC.ModernWarfare.HostProbe/AocLiveDiagnosticSession.cs").is_file(),
    "native runtime source exists": (ROOT / "native/aoc_readonly_runtime.cpp").is_file(),
    "native header exposes no game-write API": "write_field" not in read("native/aoc_readonly_runtime.h").lower(),
}

host = read("src/AOC.ModernWarfare.HostProbe/HostProbeBehaviour.cs")
plugin = read("src/AOC.ModernWarfare.HostProbe/HostProbePlugin.cs")
session = read("src/AOC.ModernWarfare.HostProbe/AocLiveDiagnosticSession.cs")
bootstrap = read("src/AOC.ModernWarfare.HostProbe/AocNativeLibraryBootstrap.cs")
project = read("src/AOC.ModernWarfare.HostProbe/AOC.ModernWarfare.HostProbe.csproj")
checks["HostProbe version is 0.3.21"] = 'PluginVersion = "0.3.21.0"' in plugin
checks["0.3.21 diagnostic overlay is present"] = "private void OnGUI()" in host and "MANUAL LIVE DIAGNOSTIC" in host
checks["Unity GUI remains reflection-resolved"] = "UnityEngine.IMGUIModule" in host and "ResolveGuiMethods" in host
checks["manual native diagnostic button exists"] = "START READ-ONLY DIAGNOSTIC" in host and '_guiType.GetMethod(\n                "Button"' in host
checks["HostProbe UI has explicit refresh and map-scan actions"] = "REFRESH GAME DATA" in host and "SCAN MAP GRAPH" in host
checks["managed Unity Update has no direct native P/Invoke"] = "DllImport" not in host and "NativeLibrary" not in host
checks["HostProbe behaviour does not initialize IL2CPP directly"] = "Il2CppReadOnlyRuntime" not in host and "AocNativeLibraryBootstrap" not in host
checks["HostProbe has no worker-thread startup path"] = "System.Threading" not in host and "new Thread" not in host and "ThreadPool" not in host
checks["HostProbe has no filesystem trace side effect"] = "AocProbeFileTrace" not in (host + plugin)
checks["HostProbe references Core assembly"] = 'ProjectReference Include="../AOC.ModernWarfare.Core/AOC.ModernWarfare.Core.csproj"' in project
checks["native bootstrap is compiled only in this manual candidate"] = '<Compile Remove="AocNativeLibraryBootstrap.cs" />' not in project
checks["plugin load marker identifies manual-only native loading"] = "native_diagnostic=MANUAL_ONLY" in plugin
checks["native sidecar is configured only in manual session"] = "AocNativeLibraryBootstrap.Configure" in session and "AocNativeLibraryBootstrap.Configure" not in plugin
checks["runtime initialization is called only from the opt-in session"] = "runtime.Initialize(IntPtr.Zero)" in session and "Il2CppReadOnlyRuntime" not in plugin
checks["native activation attempt is one-shot per process"] = "_diagnosticAttempted = true" in host
checks["diagnostic session marks its Unity main thread"] = "MarkCurrentThreadAsUnityMainThread" in session
checks["native sidecar is staged to private app cache"] = "Application.temporaryCachePath" in bootstrap and "StagePrivateCopy" in bootstrap
checks["manual session uses the versioned Core bridge"] = "new AocLiveSnapshotCoordinator(runtime)" in session
checks["overlay displays WarBorder runtime field types"] = "WarBorderSummary" in session and "WarBorder unitsByTile:" in session
checks["overlay reports multi-war CE summaries without calling them soldiers"] = "BuildFrontlineSummary" in session and "CE score, not soldiers" in session
checks["pocket candidates are only computed after the explicit map scan"] = "BuildPocketSummary(snapshot)" in session and "includeTerritoryGraph ? BuildPocketSummary" in session
checks["pocket analysis has a per-scan work bound"] = "maxNationWarPairs = 8" in session and "skippedNationWarPairs" in session
checks["UI shows pocket and WarBorder diagnostics"] = "PocketSummary" in host and "WarBorderSummary" in host

update_start = host.find("private void Update()")
update_end = host.find("private void OnGUI()", update_start + 1)
update_body = host[update_start:update_end] if update_start >= 0 and update_end > update_start else ""
checks["Unity Update method found"] = bool(update_body)
checks["Update does not call native initializer"] = "StartLiveDiagnostic(" not in update_body and "Initialize(" not in update_body
checks["Update does not capture live snapshots"] = "CaptureLiveSnapshot(" not in update_body and ".Capture(" not in update_body
checks["Update does not configure native resolver"] = "AocNativeLibraryBootstrap.Configure(" not in update_body
checks["Update reports native as manual-only"] = "NATIVE_MANUAL_ONLY" in update_body and "auto_load=OFF" in update_body
checks["native diagnostic button invokes the sole start method"] = "StartLiveDiagnostic();" in host and "InvokeGuiButton" in host

# Nation / War snapshot refreshes omit the large map by default. Full topology is a deliberate user action.
game_reader = read("src/AOC.ModernWarfare.Core/AocGameDataSnapshotReader.cs")
coordinator = read("src/AOC.ModernWarfare.Core/AocLiveSnapshotCoordinator.cs")
checks["game data reader supports map-scan gating"] = "Capture(Il2CppObjectHandle gameData, bool includeTerritoryGraph = true)" in game_reader
checks["map graph scan is guarded by includeTerritoryGraph"] = "if (includeTerritoryGraph)" in game_reader
checks["coordinator passes explicit map-scan choice"] = "CaptureFromScene(bool includeTerritoryGraph = true)" in coordinator and "CaptureFromScenePersistentDataManager(includeTerritoryGraph)" in coordinator
checks["session performs light game-data refresh by default"] = "Capture(includeTerritoryGraph: false)" in session
checks["session only scans map on explicit overlay request"] = "SCAN MAP GRAPH" in host and "CaptureLiveSnapshot(true)" in host

graph_reader = read("src/AOC.ModernWarfare.Core/AocTerritoryGraphSnapshotReader.cs")
troop_reader = read("src/AOC.ModernWarfare.Core/AocTroopManagerSnapshotReader.cs")
detector = read("src/AOC.ModernWarfare.Core/EncirclementDetector.cs")
schema = read("src/AOC.ModernWarfare.Core/RuntimeSchemaValidator.cs")
inspector = read("src/AOC.ModernWarfare.Core/Il2CppRuntimeInspector.cs")
checks["LandTile graph reader is present"] = "class AocTerritoryGraphSnapshotReader" in graph_reader
checks["graph reader validates List<LandTile> at runtime"] = "expected List<LandTile>" in graph_reader and 'ReadObjectList(nation, fieldName, AocTerritoryGraphSnapshot.RuntimeTypeName)' in graph_reader
checks["graph reader captures all four real tile neighbors"] = all(x in graph_reader for x in ['"pright"', '"pleft"', '"pup"', '"pdown"'])
checks["graph reader reads live current tile owner"] = 'ReadObject(tile, "_owner", "NationBase")' in graph_reader
checks["graph reader treats null edges as unknown"] = "NullNeighborEdgeCount" in graph_reader and "HasUnknownBoundaryEdges = true" in graph_reader
checks["GameData snapshot integrates territory graph"] = "AocTerritoryGraphSnapshotReader(_runtime).Capture(nationHandles)" in game_reader
checks["runtime inventory includes target LandTile type"] = '"LandTile"' in inspector
checks["runtime schema validates LandTile and NationBase"] = '"LandTile"' in schema and '"NationBase"' in schema
checks["WarBorder reader captures opposing countries"] = 'ReadObject(borders[i], "nation", "NationBase")' in troop_reader and 'ReadObject(borders[i], "enemy", "NationBase")' in troop_reader
checks["WarBorder unitsByTile runtime type is not assumed"] = 'GetFieldType(borders[i], "unitsByTile")' in troop_reader
checks["live pocket detector requires verified hostile edges"] = (
    "DetectFullySealedComponents" in detector
    and "node.HasUnknownBoundaryEdges" in detector
    and "hostiles.Contains(neighbor.OwnerNationId)" in detector
    and "IsHeuristic = true" in detector
)
checks["live country tile counts are not labelled manpower"] = (
    "OwnedTileCount" in game_reader and "OccupiedTileCount" in game_reader
    and "not a verified soldier headcount" in game_reader
)

frontline = read("src/AOC.ModernWarfare.Core/FrontlineOperationsEngine.cs")
checks["frontline stores combat-efficiency scores separately from manpower"] = (
    "FriendlyCombatEfficiencyScore" in frontline and "EnemyCombatEfficiencyScore" in frontline
)
checks["war participants aggregate raw CE scores by side"] = (
    "FriendlyCombatEfficiencyScore +=" in game_reader
    and "EnemyCombatEfficiencyScore +=" in game_reader
)
checks["schema validates target CE and troop-visual method names"] = (
    "GetDisplayCE" in schema and "DisplayCEtoInternal" in schema
    and "CEToStep" in schema and "UpdateWarBorder" in schema
)
checks["read-only reader does not call game write or visual mutation methods"] = (
    ".ModifyCE(" not in game_reader and ".IncreaseCE(" not in game_reader
    and ".DecreaseCE(" not in game_reader and ".CEToStep(" not in game_reader
)
tests = read("tests/AOC.ModernWarfare.Core.Tests/Program.cs")
checks["multi-country raw CE aggregation has a behavior test"] = (
    "multi-country raw combat-efficiency score is aggregated by war side" in tests
)
live_snapshot = read("src/AOC.ModernWarfare.Core/AocLiveSnapshotCoordinator.cs")
checks["snapshot diagnostics report per-war raw CE side scores"] = "war_ce_raw_scores" in live_snapshot

cpp = read("native/aoc_readonly_runtime.cpp")
bridge = read("src/AOC.ModernWarfare.Core/Il2CppNativeBridge.cs")
checks["native sidecar build identity is 0.3.21"] = "AOCMW-0.3.21;abi=1;" in cpp
checks["managed bridge requires matching 0.3.21 identity"] = "AOCMW-0.3.21;abi=1;" in bridge

packer = read("tools/package_candidate_modpack_0_3_21.py")
checks["0.3.21 packager includes HostProbe, Core and native sidecar"] = (
    "AOC.ModernWarfare.HostProbe.dll" in packer
    and "AOC.ModernWarfare.Core.dll" in packer
    and "libaoc_readonly_runtime.so" in packer
)
checks["0.3.21 packager declares manual-only diagnostic"] = "0.3.21-manual-live-diagnostic" in packer and "manual" in packer.lower()
workflow = read(".github/workflows/core-static-check.yml")
checks["CI builds pinned Android ARM64 native sidecar"] = (
    "android-native-build:" in workflow
    and 'ANDROID_ABI=arm64-v8a' in workflow
    and "aoc_readonly_runtime" in workflow
)
checks["CI includes Core assembly in HostProbe artifact"] = "AOC.ModernWarfare.Core.dll" in workflow and "aoc-modern-warfare-0.3.21-hostprobe-candidate" in workflow
checks["CI package waits for managed and native candidates"] = "needs: [hostprobe-candidate-build, android-native-build]" in workflow
checks["CI creates 0.3.21 manual diagnostic package"] = "AOC_ModernWarfare_0.3.21_ManualLiveDiagnostic_Modpack.zip" in workflow

failed = [name for name, ok in checks.items() if not ok]
for name, ok in checks.items():
    print(("PASS" if ok else "FAIL") + ": " + name)
print(f"\nRESULT: {len(checks)-len(failed)}/{len(checks)} source-contract checks passed")
if failed:
    print("Failed checks: " + ", ".join(failed), file=sys.stderr)
    raise SystemExit(1)
